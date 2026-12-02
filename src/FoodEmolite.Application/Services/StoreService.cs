using FoodEmolite.Shared.Common;
using FoodEmolite.Application.DTOs.Store;
using FoodEmolite.Application.ExternalService;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Responses;
using FoodEmolite.Application.DTOs.Email;
using FoodEmolite.Application.Templates;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodEmolite.Application.Services;

public class StoreService : IStoreService
{
    private const string ReopenRequestAction = "REQUEST_REOPEN_STORE";
    private static readonly TimeSpan ReopenRequestCooldown = TimeSpan.FromMinutes(30);

    private readonly IUnitOfWork _unitOfWork;
    private readonly ICloudinaryService _cloudinaryService;
    private readonly IActivityLogService _activityLogService;
    private readonly IEmailService _emailService;
    private readonly AdminNotificationSettingsDto _adminNotification;
    private readonly ILogger<StoreService> _logger;

    public StoreService(
        IUnitOfWork unitOfWork,
        ICloudinaryService cloudinaryService,
        IActivityLogService activityLogService,
        IEmailService emailService,
        IOptions<AdminNotificationSettingsDto> adminNotification,
        ILogger<StoreService> logger)
    {
        _unitOfWork = unitOfWork;
        _cloudinaryService = cloudinaryService;
        _activityLogService = activityLogService;
        _emailService = emailService;
        _adminNotification = adminNotification.Value;
        _logger = logger;
    }

    public async Task<BaseResponse<string>> RequestReopenAsync(long currentUserId, StoreReopenRequestDto request)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null)
            return BaseResponse<string>.Fail("Không tìm thấy cửa hàng");

        if (store.IsActive)
            return BaseResponse<string>.Fail("Cửa hàng đang hoạt động bình thường");

        var since = DateTimeHelper.VnNow - ReopenRequestCooldown;
        var lastRequest = await _unitOfWork.GetRepository<ActivityLog>()
            .Query()
            .AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode && x.Action == ReopenRequestAction && x.CreatedAt >= since)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => (DateTime?)x.CreatedAt)
            .FirstOrDefaultAsync();

        if (lastRequest.HasValue)
        {
            var waitMinutes = (int)Math.Ceiling((lastRequest.Value + ReopenRequestCooldown - DateTimeHelper.VnNow).TotalMinutes);
            return BaseResponse<string>.Fail($"Bạn vừa gửi yêu cầu, vui lòng chờ {waitMinutes} phút nữa");
        }

        var account = await _unitOfWork.GetRepository<Account>().FirstOrDefaultAsync(x => x.Id == currentUserId);
        var profile = await _unitOfWork.GetRepository<AccountProfile>().FirstOrDefaultAsync(x => x.AccountId == currentUserId);
        var ownerName = !string.IsNullOrWhiteSpace(profile?.FullName) ? profile.FullName : account?.Username ?? "Đại lý";
        var message = request.Message?.Trim();

        var portal = _adminNotification.AdminPortalUrl.TrimEnd('/');
        var adminUrl = $"{portal}/food/stores?keyword={Uri.EscapeDataString(store.StoreName)}";

        var html = StoreReopenEmailTemplate.Build(
            storeName: store.StoreName,
            storeRefCode: store.RefCode ?? string.Empty,
            storePhone: store.PhoneNumber,
            storeAddress: store.Address,
            ownerName: ownerName,
            ownerEmail: account?.Email,
            message: message,
            requestedAt: DateTimeHelper.VnNow,
            adminUrl: adminUrl);

        try
        {
            await _emailService.SendEmailAsync(_adminNotification.Emails, $"[FoodEmolite] Yêu cầu mở lại cửa hàng \"{store.StoreName}\"", html);
        }
        catch (EmailConfigurationException ex)
        {
            _logger.LogError("Không gửi được mail yêu cầu mở lại cửa hàng {StoreRefCode}: thiếu cấu hình — {Reason}", store.RefCode, ex.Message);
            return BaseResponse<string>.Fail("Hệ thống chưa cấu hình gửi mail, vui lòng liên hệ quản trị viên");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gửi mail yêu cầu mở lại cửa hàng {StoreRefCode} tới {Recipients} thất bại",
                store.RefCode, string.Join(", ", _adminNotification.Emails));
            return BaseResponse<string>.Fail("Không gửi được yêu cầu, vui lòng thử lại sau");
        }

        await _activityLogService.LogAgentActionAsync(currentUserId, null, ReopenRequestAction,
            $"Gửi yêu cầu mở lại cửa hàng \"{store.StoreName}\"{(string.IsNullOrEmpty(message) ? "" : $": {message}")}",
            store.RefCode, targetType: "STORE", targetId: store.Id);

        return BaseResponse<string>.Success("Đã gửi yêu cầu tới quản trị viên");
    }

    public async Task<BaseResponse<string>> CreateAsync(long currentUserId, CreateStoreRequestDto request)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();

        string? thumbnailFileRefCode = null;

        if (request.ThumbnailFile != null && request.ThumbnailFile.Length > 0)
        {
            var uploadResult = await _cloudinaryService.UploadStoreImageAsync(
                request.ThumbnailFile);

            if (!uploadResult.IsSuccess)
                return BaseResponse<string>.Fail(uploadResult.Message);

            thumbnailFileRefCode = uploadResult.Data;
        }

        var store = new Store
        {
            RefCode = Guid.NewGuid().ToString().ToUpper(),
            StoreName = request.StoreName,
            OwnerAccountId = request.OwnerAccountId,
            ThumbnailUrl = thumbnailFileRefCode,
            PhoneNumber = request.PhoneNumber,
            Address = request.Address,
            Description = request.Description,
            IsActive = true,
            IsApproved = true,
            IsDeleted = false,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        };

        await repoStore.AddAsync(store);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAsync(
            currentUserId > 0 ? "Agent" : "System",
            currentUserId > 0 ? currentUserId : null,
            null,
            "CREATE_STORE",
            $"Tạo cửa hàng \"{store.StoreName}\"",
            store.RefCode, targetType: "STORE", targetId: store.Id);

        return BaseResponse<string>.Success("Create store successfully");
    }

    public async Task<BaseResponse<string>> UpdateAsync(long id, long currentUserId, UpdateStoreRequestDto request)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();

        var store = await repoStore.FirstOrDefaultAsync(x =>
            x.Id == id &&
            !x.IsDeleted);

        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var oldStoreName = store.StoreName;
        var changes = new ChangeSummary();

        if (request.ThumbnailFile != null && request.ThumbnailFile.Length > 0)
        {
            var uploadResult = await _cloudinaryService.UploadStoreImageAsync(
                request.ThumbnailFile);

            if (!uploadResult.IsSuccess)
                return BaseResponse<string>.Fail(uploadResult.Message);

            store.ThumbnailUrl = uploadResult.Data;
            changes.Note("Đổi ảnh cửa hàng");
        }

        changes
            .Text("Tên", store.StoreName, request.StoreName)
            .Text("Số điện thoại", store.PhoneNumber, request.PhoneNumber)
            .Text("Địa chỉ", store.Address, request.Address)
            .Text("Mô tả", store.Description, request.Description)
            .Flag("Trạng thái", store.IsActive, request.IsActive, "Đang hoạt động", "Ngừng hoạt động");

        store.StoreName = request.StoreName;
        store.PhoneNumber = request.PhoneNumber;
        store.Address = request.Address;
        store.Description = request.Description;
        store.IsActive = request.IsActive;
        store.UpdatedAt = DateTimeHelper.VnNow;
        store.UpdatedBy = currentUserId;

        repoStore.Update(store);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "UPDATE_STORE", changes.Describe($"Cập nhật thông tin cửa hàng \"{oldStoreName}\""), store.RefCode, targetType: "STORE", targetId: store.Id);

        return BaseResponse<string>.Success("Update store successfully");
    }

    public async Task<BaseResponse<string>> SetApprovalAsync(long id, long currentUserId, bool isApproved)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();

        var store = await repoStore.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        if (store.IsApproved == isApproved)
            return BaseResponse<string>.Fail(isApproved ? "Cửa hàng đã được duyệt" : "Cửa hàng đã bị từ chối");

        store.IsApproved = isApproved;
        store.UpdatedAt = DateTimeHelper.VnNow;
        store.UpdatedBy = currentUserId;

        repoStore.Update(store);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, isApproved ? "APPROVE_STORE" : "REJECT_STORE",
            $"{(isApproved ? "Duyệt" : "Từ chối")} cửa hàng \"{store.StoreName}\"", store.RefCode, targetType: "STORE", targetId: store.Id);

        return BaseResponse<string>.Success(isApproved ? "Đã duyệt cửa hàng" : "Đã từ chối cửa hàng");
    }

    public async Task<BaseResponse<string>> DeleteAsync(long id, long currentUserId)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();

        var store = await repoStore.FirstOrDefaultAsync(x =>
            x.Id == id );

        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        store.IsDeleted = true;
        store.UpdatedAt = DateTimeHelper.VnNow;
        store.UpdatedBy = currentUserId;

        repoStore.Update(store);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "DELETE_STORE", $"Xoá cửa hàng \"{store.StoreName}\"", store.RefCode);

        return BaseResponse<string>.Success("Delete store successfully");
    }

    public async Task<BaseTableResponse<StoreResponseDto>> GetAllAsync(int page, int pageSize, string? keyword = null, bool? isActive = null)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();

        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 10 : pageSize;

        var query = repoStore
            .Query()
            .AsNoTracking()
            .Where(x => !x.IsDeleted);

        var trimmedKeyword = keyword?.Trim();

        if (!string.IsNullOrWhiteSpace(trimmedKeyword))
        {
            query = query.Where(x => x.StoreName.Contains(trimmedKeyword));
        }

        if (isActive.HasValue)
        {
            query = query.Where(x => x.IsActive == isActive.Value);
        }

        var totalRecords = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new StoreResponseDto
            {
                Id = x.Id,
                RefCode = x.RefCode,
                OwnerAccountId = x.OwnerAccountId,
                StoreName = x.StoreName,
                ThumbnailUrl = !string.IsNullOrWhiteSpace(x.ThumbnailUrl)
                    ? _cloudinaryService.BuildImageUrl(x.ThumbnailUrl)
                    : null,
                PhoneNumber = x.PhoneNumber,
                Address = x.Address,
                Description = x.Description,
                CreatedAt = x.CreatedAt,
                IsActive = x.IsActive,
                IsApproved = x.IsApproved
            })
            .ToListAsync();

        return new BaseTableResponse<StoreResponseDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords
        };
    }

    public async Task<BaseResponse<StoreResponseDto>> GetDetailAsync(long id)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();

        var store = await repoStore.FirstOrDefaultAsync(x =>
            x.Id == id);

        if (store is null)
            return BaseResponse<StoreResponseDto>.Fail("Store not found");

        return BaseResponse<StoreResponseDto>.Success(new StoreResponseDto
        {
            Id = store.Id,
            RefCode = store.RefCode,
            OwnerAccountId = store.OwnerAccountId,
            StoreName = store.StoreName,
            ThumbnailUrl = !string.IsNullOrWhiteSpace(store.ThumbnailUrl)
                ? _cloudinaryService.BuildImageUrl(store.ThumbnailUrl)
                : null,
            PhoneNumber = store.PhoneNumber,
            Address = store.Address,
            Description = store.Description,
            IsActive = store.IsActive,
            IsApproved = store.IsApproved,
            AllowCash = store.AllowCash,
            AllowBankTransfer = store.AllowBankTransfer,
            CreatedAt = store.CreatedAt
        });
    }

    public async Task<BaseResponse<string>> UpdateMyPaymentMethodsAsync(long currentUserId, UpdateStorePaymentMethodsRequestDto request)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();
        var queryBankAccount = _unitOfWork.GetRepository<BankAccount>().Query().AsNoTracking();

        if (!request.AllowCash && !request.AllowBankTransfer)
            return BaseResponse<string>.Fail("Phải bật ít nhất một phương thức thanh toán");

        var store = await repoStore.FirstOrDefaultAsync(x => x.OwnerAccountId == currentUserId && !x.IsDeleted);

        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        store.AllowCash = request.AllowCash;
        store.AllowBankTransfer = request.AllowBankTransfer;
        store.UpdatedAt = DateTimeHelper.VnNow;
        repoStore.Update(store);
        await _unitOfWork.SaveChangesAsync();

        var methods = string.Join(", ", new[] { request.AllowCash ? "Tiền mặt" : null, request.AllowBankTransfer ? "Chuyển khoản" : null }.Where(x => x != null));
        await _activityLogService.LogAgentActionAsync(currentUserId, null, "UPDATE_STORE", $"Cập nhật phương thức thanh toán: {methods}", store.RefCode, targetType: "STORE", targetId: store.Id);

        if (request.AllowBankTransfer && !await queryBankAccount.AnyAsync(x => x.AccountId == currentUserId && x.IsActive))
            return BaseResponse<string>.Success("NO_BANK_ACCOUNT", "Đã lưu. Cửa hàng chưa có tài khoản ngân hàng nên khách chưa chuyển khoản được");

        return BaseResponse<string>.Success("OK", "Đã lưu phương thức thanh toán");
    }

    public async Task<BaseResponse<StoreResponseDto>> GetByRefCodeAsync(string refCode)
    {
        var repoStore = _unitOfWork.GetRepository<Store>();

        var store = await repoStore.FirstOrDefaultAsync(x =>
            x.RefCode == refCode &&
            !x.IsDeleted &&
            x.IsActive);

        if (store is null)
            return BaseResponse<StoreResponseDto>.Fail("Store not found");

        return BaseResponse<StoreResponseDto>.Success(new StoreResponseDto
        {
            Id = store.Id,
            RefCode = store.RefCode,
            OwnerAccountId = store.OwnerAccountId,
            StoreName = store.StoreName,
            ThumbnailUrl = !string.IsNullOrWhiteSpace(store.ThumbnailUrl)
                ? _cloudinaryService.BuildImageUrl(store.ThumbnailUrl)
                : null,
            PhoneNumber = store.PhoneNumber,
            Address = store.Address,
            Description = store.Description,
            IsActive = store.IsActive,
            IsApproved = store.IsApproved,
            AllowCash = store.AllowCash,
            AllowBankTransfer = store.AllowBankTransfer,
            CreatedAt = store.CreatedAt
        });
    }
}