using FoodEmolite.Application.DTOs.OrderLink;
using FoodEmolite.Application.DTOs.Realtime;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace FoodEmolite.Application.Services;

public class OrderLinkService : IOrderLinkService
{
    public const string Active = "ACTIVE";
    public const string Paused = "PAUSED";
    public const string Expired = "EXPIRED";
    public const string Ended = "ENDED";

    private const string TargetType = "ORDER_LINK";
    private const string CodeChars = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int CodeLength = 12;
    private const int MinDurationMinutes = 5;
    private const int MaxDurationMinutes = 30 * 24 * 60;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IActivityLogService _activityLogService;
    private readonly IRealtimeNotificationService _realtimeNotificationService;

    public OrderLinkService(
        IUnitOfWork unitOfWork,
        IActivityLogService activityLogService,
        IRealtimeNotificationService realtimeNotificationService)
    {
        _unitOfWork = unitOfWork;
        _activityLogService = activityLogService;
        _realtimeNotificationService = realtimeNotificationService;
    }

    public async Task<BaseTableResponse<OrderLinkResponseDto>> SearchAsync(long currentUserId, BaseSearchRequest<OrderLinkSearchRequest> request)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 10 : request.PageSize;

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null || string.IsNullOrWhiteSpace(store.RefCode))
            return new BaseTableResponse<OrderLinkResponseDto> { Items = [], Page = page, PageSize = pageSize };

        await ExpireDueLinksAsync(store.RefCode);

        var query = _unitOfWork.GetRepository<StoreOrderLink>()
            .Query()
            .AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode);

        var status = request.SearchParams?.Status;

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status);

        var total = await query.CountAsync();

        var links = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var linkIds = links.Select(x => x.Id).ToList();

        var orderCounts = await _unitOfWork.GetRepository<Order>()
            .Query()
            .AsNoTracking()
            .Where(x => x.OrderLinkId != null && linkIds.Contains(x.OrderLinkId.Value))
            .GroupBy(x => x.OrderLinkId!.Value)
            .Select(g => new { LinkId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.LinkId, x => x.Count);

        var creatorNames = await _unitOfWork.GetRepository<ActivityLog>()
            .Query()
            .AsNoTracking()
            .Where(x => x.TargetType == TargetType && x.Action == "CREATE_ORDER_LINK" && x.TargetId != null && linkIds.Contains(x.TargetId.Value))
            .Select(x => new { LinkId = x.TargetId!.Value, x.ActorName })
            .ToListAsync();

        var items = links.Select(link =>
        {
            var dto = ToDto(link);
            dto.OrderCount = orderCounts.GetValueOrDefault(link.Id);
            dto.CreatedByName = creatorNames.FirstOrDefault(x => x.LinkId == link.Id)?.ActorName;
            return dto;
        }).ToList();

        return new BaseTableResponse<OrderLinkResponseDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalRecords = total
        };
    }

    public async Task<BaseResponse<OrderLinkResponseDto>> CreateAsync(long currentUserId, CreateOrderLinkRequestDto request)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null || string.IsNullOrWhiteSpace(store.RefCode))
            return BaseResponse<OrderLinkResponseDto>.Fail("Không tìm thấy cửa hàng");

        if (request.DurationMinutes < MinDurationMinutes || request.DurationMinutes > MaxDurationMinutes)
            return BaseResponse<OrderLinkResponseDto>.Fail("Thời gian tồn tại phải từ 5 phút đến 30 ngày");

        var repoLink = _unitOfWork.GetRepository<StoreOrderLink>();

        string code;

        do
        {
            code = RandomNumberGenerator.GetString(CodeChars, CodeLength);
        }
        while (await repoLink.AnyAsync(x => x.Code == code));

        var now = DateTimeHelper.VnNow;

        var link = new StoreOrderLink
        {
            StoreRefCode = store.RefCode,
            Code = code,
            Name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim(),
            Status = Active,
            DurationMinutes = request.DurationMinutes,
            ExpiresAt = now.AddMinutes(request.DurationMinutes),
            CreatedBy = currentUserId
        };

        await repoLink.AddAsync(link);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(
            currentUserId, null, "CREATE_ORDER_LINK",
            $"Tạo link đặt món \"{link.Code}\"{NameSuffix(link)} — hiệu lực {DurationText(link.DurationMinutes)}, hết hạn lúc {link.ExpiresAt:HH:mm dd/MM/yyyy}",
            store.RefCode, TargetType, link.Id);

        await BroadcastAsync(link);

        return BaseResponse<OrderLinkResponseDto>.Success(ToDto(link), "Tạo link đặt món thành công");
    }

    public async Task<BaseResponse<string>> PauseAsync(long currentUserId, long id)
    {
        var (link, error) = await GetOwnedLinkAsync(currentUserId, id);

        if (error != null)
            return BaseResponse<string>.Fail(error);

        if (link!.Status != Active)
            return BaseResponse<string>.Fail("Chỉ có thể tạm dừng link đang hoạt động");

        link.Status = Paused;
        link.PausedAt = DateTimeHelper.VnNow;
        link.UpdatedBy = currentUserId;

        _unitOfWork.GetRepository<StoreOrderLink>().Update(link);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "PAUSE_ORDER_LINK", $"Tạm dừng link đặt món \"{link.Code}\"{NameSuffix(link)}", link.StoreRefCode, TargetType, link.Id);

        await BroadcastAsync(link);

        return BaseResponse<string>.Success("Đã tạm dừng link");
    }

    public async Task<BaseResponse<string>> ResumeAsync(long currentUserId, long id)
    {
        var (link, error) = await GetOwnedLinkAsync(currentUserId, id);

        if (error != null)
            return BaseResponse<string>.Fail(error);

        if (link!.Status != Paused)
            return BaseResponse<string>.Fail("Chỉ có thể tiếp tục link đang tạm dừng");

        link.Status = Active;
        link.PausedAt = null;
        link.UpdatedBy = currentUserId;

        _unitOfWork.GetRepository<StoreOrderLink>().Update(link);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "RESUME_ORDER_LINK", $"Tiếp tục link đặt món \"{link.Code}\"{NameSuffix(link)}", link.StoreRefCode, TargetType, link.Id);

        await BroadcastAsync(link);

        return BaseResponse<string>.Success("Đã tiếp tục link");
    }

    public async Task<BaseResponse<string>> EndAsync(long currentUserId, long id)
    {
        var (link, error) = await GetOwnedLinkAsync(currentUserId, id);

        if (error != null)
            return BaseResponse<string>.Fail(error);

        if (link!.Status != Active && link.Status != Paused)
            return BaseResponse<string>.Fail("Link đã kết thúc");

        link.Status = Ended;
        link.EndedAt = DateTimeHelper.VnNow;
        link.EndedAutomatically = false;
        link.UpdatedBy = currentUserId;

        _unitOfWork.GetRepository<StoreOrderLink>().Update(link);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "END_ORDER_LINK", $"Kết thúc link đặt món \"{link.Code}\"{NameSuffix(link)} trước hạn", link.StoreRefCode, TargetType, link.Id);

        await BroadcastAsync(link);

        return BaseResponse<string>.Success("Đã kết thúc link");
    }

    public async Task<BaseResponse<string>> ExtendAsync(long currentUserId, long id, int minutes)
    {
        var (link, error) = await GetOwnedLinkAsync(currentUserId, id);

        if (error != null)
            return BaseResponse<string>.Fail(error);

        if (link!.Status != Active && link.Status != Paused)
            return BaseResponse<string>.Fail("Chỉ gia hạn được link đang hoạt động hoặc tạm dừng");

        var now = DateTimeHelper.VnNow;

        if (minutes < MinDurationMinutes || link.ExpiresAt.AddMinutes(minutes) > now.AddMinutes(MaxDurationMinutes))
            return BaseResponse<string>.Fail("Thời gian gia hạn phải từ 5 phút và thời hạn còn lại không quá 30 ngày");

        link.ExpiresAt = link.ExpiresAt.AddMinutes(minutes);
        link.DurationMinutes += minutes;
        link.UpdatedBy = currentUserId;

        _unitOfWork.GetRepository<StoreOrderLink>().Update(link);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "EXTEND_ORDER_LINK",
            $"Gia hạn link đặt món \"{link.Code}\"{NameSuffix(link)} thêm {DurationText(minutes)}, hết hạn lúc {link.ExpiresAt:HH:mm dd/MM/yyyy}", link.StoreRefCode, TargetType, link.Id);

        await BroadcastAsync(link);

        return BaseResponse<string>.Success("Đã gia hạn link");
    }

    public async Task<BaseResponse<List<OrderLinkLogDto>>> GetLogsAsync(long currentUserId, long id)
    {
        var (link, error) = await GetOwnedLinkAsync(currentUserId, id);

        if (error != null)
            return BaseResponse<List<OrderLinkLogDto>>.Fail(error);

        var logs = await _unitOfWork.GetRepository<ActivityLog>()
            .Query()
            .AsNoTracking()
            .Where(x => x.TargetType == TargetType && x.TargetId == link!.Id && x.StoreRefCode == link.StoreRefCode)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => new OrderLinkLogDto
            {
                Action = x.Action,
                ActorType = x.ActorType,
                ActorName = x.ActorName,
                Description = x.Description,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();

        return BaseResponse<List<OrderLinkLogDto>>.Success(logs);
    }

    public async Task<BaseResponse<ResolveOrderLinkResponseDto>> ResolveAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return BaseResponse<ResolveOrderLinkResponseDto>.Fail("Link không hợp lệ");

        var link = await _unitOfWork.GetRepository<StoreOrderLink>().FirstOrDefaultAsync(x => x.Code == code);

        if (link is null)
            return BaseResponse<ResolveOrderLinkResponseDto>.Fail("Link không tồn tại");

        if ((link.Status == Active || link.Status == Paused) && link.ExpiresAt <= DateTimeHelper.VnNow)
            await ExpireDueLinksAsync(link.StoreRefCode);

        var store = await _unitOfWork.GetRepository<Store>().FirstOrDefaultAsync(x =>
            x.RefCode == link.StoreRefCode &&
            x.IsActive &&
            !x.IsDeleted);

        if (store is null)
            return BaseResponse<ResolveOrderLinkResponseDto>.Fail("Cửa hàng không còn hoạt động");

        return BaseResponse<ResolveOrderLinkResponseDto>.Success(new ResolveOrderLinkResponseDto
        {
            Code = link.Code,
            StoreRefCode = link.StoreRefCode,
            StoreName = store.StoreName,
            Status = link.Status,
            ExpiresAt = link.ExpiresAt
        });
    }

    public async Task<(long? LinkId, string? Error)> ValidateForOrderAsync(string? code, string storeRefCode)
    {
        if (string.IsNullOrWhiteSpace(code))
            return (null, null);

        var link = await _unitOfWork.GetRepository<StoreOrderLink>().FirstOrDefaultAsync(x => x.Code == code);

        if (link is null || link.StoreRefCode != storeRefCode)
            return (null, "Link đặt món không hợp lệ");

        if (link.Status == Paused)
            return (null, "Link đặt món đang tạm dừng");

        if (link.Status != Active || link.ExpiresAt <= DateTimeHelper.VnNow)
            return (null, "Link đặt món đã hết hiệu lực");

        return (link.Id, null);
    }

    public Task ExpireDueLinksAsync() => ExpireDueLinksAsync(null);

    private async Task ExpireDueLinksAsync(string? storeRefCode)
    {
        var repoLink = _unitOfWork.GetRepository<StoreOrderLink>();
        var now = DateTimeHelper.VnNow;

        var query = repoLink.Query().Where(x => (x.Status == Active || x.Status == Paused) && x.ExpiresAt <= now);

        if (storeRefCode != null)
            query = query.Where(x => x.StoreRefCode == storeRefCode);

        var dueLinks = await query.ToListAsync();

        if (dueLinks.Count == 0)
            return;

        foreach (var link in dueLinks)
        {
            link.Status = Expired;
            link.EndedAt = link.ExpiresAt;
            link.EndedAutomatically = true;
            repoLink.Update(link);
        }

        await _unitOfWork.SaveChangesAsync();

        foreach (var link in dueLinks)
        {
            await _activityLogService.LogAsync(
                "System", null, "Hệ thống", "EXPIRE_ORDER_LINK",
                $"Link đặt món \"{link.Code}\"{NameSuffix(link)} tự động hết hạn lúc {link.ExpiresAt:HH:mm dd/MM/yyyy}",
                link.StoreRefCode, TargetType, link.Id);

            await BroadcastAsync(link);
        }
    }

    private async Task<(StoreOrderLink? Link, string? Error)> GetOwnedLinkAsync(long currentUserId, long id)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);

        if (store is null || string.IsNullOrWhiteSpace(store.RefCode))
            return (null, "Không tìm thấy cửa hàng");

        await ExpireDueLinksAsync(store.RefCode);

        var link = await _unitOfWork.GetRepository<StoreOrderLink>().FirstOrDefaultAsync(x => x.Id == id && x.StoreRefCode == store.RefCode);

        return link is null ? (null, "Không tìm thấy link") : (link, null);
    }

    private Task BroadcastAsync(StoreOrderLink link)
        => _realtimeNotificationService.NotifyOrderLinkStatusChangedAsync(new OrderLinkStatusChangedDto
        {
            Id = link.Id,
            Code = link.Code,
            StoreRefCode = link.StoreRefCode,
            Status = link.Status,
            ExpiresAt = link.ExpiresAt
        });

    private static OrderLinkResponseDto ToDto(StoreOrderLink link) => new()
    {
        Id = link.Id,
        Code = link.Code,
        Name = link.Name,
        Status = link.Status,
        DurationMinutes = link.DurationMinutes,
        CreatedAt = link.CreatedAt,
        ExpiresAt = link.ExpiresAt,
        PausedAt = link.PausedAt,
        EndedAt = link.EndedAt,
        EndedAutomatically = link.EndedAutomatically
    };

    private static string NameSuffix(StoreOrderLink link)
        => string.IsNullOrWhiteSpace(link.Name) ? string.Empty : $" ({link.Name})";

    private static string DurationText(int minutes)
    {
        if (minutes % (24 * 60) == 0)
            return $"{minutes / (24 * 60)} ngày";

        if (minutes % 60 == 0)
            return $"{minutes / 60} giờ";

        return minutes > 60 ? $"{minutes / 60} giờ {minutes % 60} phút" : $"{minutes} phút";
    }
}
