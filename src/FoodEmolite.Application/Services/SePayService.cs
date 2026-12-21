using FoodEmolite.Application.DTOs.SePay;
using FoodEmolite.Application.ExternalService;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace FoodEmolite.Application.Services;

public class SePayService : ISePayService
{
    private const string AuthorizationPrefix = "Apikey ";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IOrderService _orderService;
    private readonly IActivityLogService _activityLogService;
    private readonly ISePayClient _sePayClient;
    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _cache;
    private readonly ILogger<SePayService> _logger;
    private readonly IRealtimeNotificationService _realtimeNotificationService;

    public SePayService(
        IUnitOfWork unitOfWork,
        IOrderService orderService,
        IActivityLogService activityLogService,
        ISePayClient sePayClient,
        IConfiguration configuration,
        IMemoryCache cache,
        ILogger<SePayService> logger,
        IRealtimeNotificationService realtimeNotificationService)
    {
        _realtimeNotificationService = realtimeNotificationService;
        _sePayClient = sePayClient;
        _configuration = configuration;
        _cache = cache;
        _unitOfWork = unitOfWork;
        _orderService = orderService;
        _activityLogService = activityLogService;
        _logger = logger;
    }

    public async Task<BaseResponse<SePayStatusDto>> GetStatusAsync(long currentUserId)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<SePayStatusDto>.Fail("Store not found");

        var link = await _unitOfWork.GetRepository<SePayLink>().FirstOrDefaultAsync(x => x.StoreRefCode == store.RefCode);
        var now = DateTimeHelper.VnNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        return BaseResponse<SePayStatusDto>.Success(new SePayStatusDto
        {
            // Nhân viên xem giao dịch cần biết đã kết nối chưa, nhưng không được thấy khoá.
            ApiKey = store.OwnerAccountId == currentUserId ? link?.ApiKey : null,
            IsConnected = link?.ApiKey != null,
            HasApiToken = link?.ApiToken != null,
            LastReceivedAt = link?.LastReceivedAt,
            MonthlyTransactions = await _unitOfWork.GetRepository<SePayTransaction>().Query()
                .CountAsync(x => x.StoreRefCode == store.RefCode && x.CreatedAt >= monthStart)
        });
    }

    public async Task<BaseResponse<SePayStatusDto>> GenerateKeyAsync(long currentUserId)
    {
        var repoLink = _unitOfWork.GetRepository<SePayLink>();

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null || string.IsNullOrWhiteSpace(store.RefCode))
            return BaseResponse<SePayStatusDto>.Fail("Store not found");

        var link = await repoLink.FirstOrDefaultAsync(x => x.StoreRefCode == store.RefCode);

        if (link is null)
        {
            link = new SePayLink { StoreRefCode = store.RefCode, CreatedBy = currentUserId };
            await repoLink.AddAsync(link);
        }

        link.ApiKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        link.LastReceivedAt = null;
        link.UpdatedBy = currentUserId;

        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "UPDATE_STORE", "Tạo khoá kết nối SePay", store.RefCode, targetType: "STORE", targetId: store.Id);

        return await GetStatusAsync(currentUserId);
    }

    public async Task<BaseResponse<string>> DisconnectAsync(long currentUserId)
    {
        var repoLink = _unitOfWork.GetRepository<SePayLink>();

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var link = await repoLink.FirstOrDefaultAsync(x => x.StoreRefCode == store.RefCode);
        if (link is null)
            return BaseResponse<string>.Fail("Cửa hàng chưa kết nối SePay");

        repoLink.Remove(link);
        await _unitOfWork.SaveChangesAsync();

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "UPDATE_STORE", "Ngắt kết nối SePay", store.RefCode, targetType: "STORE", targetId: store.Id);

        return BaseResponse<string>.Success("OK", "Đã ngắt kết nối SePay");
    }

    public async Task<BaseResponse<string>> SaveApiTokenAsync(long currentUserId, SaveSePayTokenRequestDto request)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var link = await _unitOfWork.GetRepository<SePayLink>().FirstOrDefaultAsync(x => x.StoreRefCode == store.RefCode);
        if (link is null)
            return BaseResponse<string>.Fail("Vui lòng tạo khoá kết nối trước");

        var token = request.ApiToken?.Trim();
        var today = DateTimeHelper.VnNow.Date;

        if (!string.IsNullOrWhiteSpace(token))
        {
            if (token.Any(x => x < 33 || x > 126))
                return BaseResponse<string>.Fail("API Token không hợp lệ");

            try
            {
                await _sePayClient.GetTransactionsAsync(token, today, today);
            }
            catch (SePayException ex)
            {
                return BaseResponse<string>.Fail(ex.Message);
            }
        }

        link.ApiToken = string.IsNullOrWhiteSpace(token) ? null : SecretProtector.Protect(token, _configuration["Jwt:SecretKey"]!);
        link.UpdatedBy = currentUserId;
        await _unitOfWork.SaveChangesAsync();

        _cache.Remove($"sepay-{store.RefCode}");
        await _activityLogService.LogAgentActionAsync(currentUserId, null, "UPDATE_STORE", link.ApiToken is null ? "Gỡ API Token SePay" : "Lưu API Token SePay", store.RefCode, targetType: "STORE", targetId: store.Id);

        return BaseResponse<string>.Success("OK", link.ApiToken is null ? "Đã gỡ API Token" : "Đã lưu API Token");
    }

    public async Task<BaseResponse<BaseTableResponse<SePayTransactionDto>>> SearchTransactionsAsync(long currentUserId, BaseSearchRequest<SePayTransactionSearchRequest> request)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 10 : request.PageSize;

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<BaseTableResponse<SePayTransactionDto>>.Fail("Store not found");

        var link = await _unitOfWork.GetRepository<SePayLink>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.StoreRefCode == store.RefCode);
        var token = link?.ApiToken is null ? null : SecretProtector.Unprotect(link.ApiToken, _configuration["Jwt:SecretKey"]!);
        var repoOrder = _unitOfWork.GetRepository<Order>();
        var status = request.SearchParams?.Status;
        var keyword = request.SearchParams?.Keyword?.Trim().ToLower();
        var toDate = (request.SearchParams?.ToDate ?? DateTimeHelper.VnNow).Date;
        var fromDate = (request.SearchParams?.FromDate ?? toDate.AddDays(-30)).Date;
        var endDate = toDate.AddDays(1);

        var query = _unitOfWork.GetRepository<SePayTransaction>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode)
            .Select(x => new SePayTransactionDto
            {
                Id = x.Id,
                TransactionId = x.TransactionId,
                TransactionDate = x.TransactionDate,
                Gateway = x.Gateway,
                AccountNumber = x.AccountNumber,
                Amount = x.Amount,
                Content = x.Content,
                ReferenceCode = x.ReferenceCode,
                Status = x.Status,
                Note = x.Note,
                OrderId = x.OrderId,
                OrderCode = repoOrder.Query().Where(o => o.Id == x.OrderId).Select(o => o.OrderCode).FirstOrDefault()
            });

        int total;
        List<SePayTransactionDto> items;

        if (token is null)
        {
            query = query.Where(x => x.TransactionDate >= fromDate && x.TransactionDate < endDate);

            if (status != null)
                query = query.Where(x => x.Status == status);

            if (!string.IsNullOrWhiteSpace(keyword))
                query = query.Where(x => (x.Content != null && x.Content.ToLower().Contains(keyword))
                                         || (x.ReferenceCode != null && x.ReferenceCode.ToLower().Contains(keyword))
                                         || (x.OrderCode != null && x.OrderCode.ToLower().Contains(keyword)));

            total = await query.CountAsync();
            items = await query.OrderByDescending(x => x.TransactionDate).ThenByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        }
        else
        {
            var cacheKey = $"sepay-{store.RefCode}";

            if (!_cache.TryGetValue(cacheKey, out (DateTime From, DateTime To, List<SePayTransactionDto> Items) cached) || cached.From != fromDate || cached.To != toDate)
            {
                try
                {
                    cached = (fromDate, toDate, await _sePayClient.GetTransactionsAsync(token, fromDate, toDate));
                }
                catch (SePayException ex)
                {
                    return BaseResponse<BaseTableResponse<SePayTransactionDto>>.Fail(ex.Message);
                }

                _cache.Set(cacheKey, cached, TimeSpan.FromSeconds(10));
            }

            var ids = cached.Items.Select(x => x.TransactionId).ToList();
            var received = await query.Where(x => ids.Contains(x.TransactionId)).ToDictionaryAsync(x => x.TransactionId);

            var rows = cached.Items
                .Select(x => received.TryGetValue(x.TransactionId, out var row) ? row : x)
                .Where(x => status == null || x.Status == status)
                .Where(x => string.IsNullOrWhiteSpace(keyword)
                            || (x.Content ?? "").ToLower().Contains(keyword)
                            || (x.ReferenceCode ?? "").ToLower().Contains(keyword)
                            || (x.OrderCode ?? "").ToLower().Contains(keyword))
                .OrderByDescending(x => x.TransactionDate)
                .ToList();

            total = rows.Count;
            items = rows.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        }

        return BaseResponse<BaseTableResponse<SePayTransactionDto>>.Success(new BaseTableResponse<SePayTransactionDto> { Items = items, Page = page, PageSize = pageSize, TotalRecords = total });
    }

    public async Task<BaseResponse<string>> MarkHandledAsync(long currentUserId, long id)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var affected = await _unitOfWork.GetRepository<SePayTransaction>().Query()
            .Where(x => x.Id == id && x.StoreRefCode == store.RefCode && x.Status == SePayTransactionStatus.Unmatched)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, SePayTransactionStatus.Handled)
                .SetProperty(x => x.UpdatedAt, DateTimeHelper.VnNow)
                .SetProperty(x => x.UpdatedBy, currentUserId));

        return affected == 0
            ? BaseResponse<string>.Fail("Không tìm thấy giao dịch chưa khớp")
            : BaseResponse<string>.Success("OK", "Đã đánh dấu đã xử lý");
    }

    public async Task<BaseResponse<int>> SyncTransactionsAsync(long currentUserId, SyncSePayTransactionsRequestDto request)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<int>.Fail("Store not found");

        var link = await _unitOfWork.GetRepository<SePayLink>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.StoreRefCode == store.RefCode);
        if (link?.ApiToken is null)
            return BaseResponse<int>.Fail("Chưa có API Token SePay, thêm token trong Cài đặt SePay để đồng bộ");

        var toDate = (request.ToDate ?? DateTimeHelper.VnNow).Date;
        var fromDate = (request.FromDate ?? toDate.AddDays(-30)).Date;
        if (fromDate > toDate)
            return BaseResponse<int>.Fail("Khoảng thời gian không hợp lệ");
        if ((toDate - fromDate).TotalDays > 366)
            return BaseResponse<int>.Fail("Chỉ đồng bộ tối đa 1 năm mỗi lần");

        List<SePayTransactionDto> remote;
        try
        {
            remote = await _sePayClient.GetTransactionsAsync(SecretProtector.Unprotect(link.ApiToken, _configuration["Jwt:SecretKey"]!), fromDate, toDate);
        }
        catch (SePayException ex)
        {
            return BaseResponse<int>.Fail(ex.Message);
        }

        remote = remote.Where(x => x.Amount > 0 && !string.IsNullOrEmpty(x.TransactionId)).DistinctBy(x => x.TransactionId).ToList();

        var repoTransaction = _unitOfWork.GetRepository<SePayTransaction>();
        var ids = remote.Select(x => x.TransactionId).ToList();
        var existing = (await repoTransaction.Query().AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode && ids.Contains(x.TransactionId))
            .Select(x => x.TransactionId)
            .ToListAsync()).ToHashSet();

        remote = remote.Where(x => !existing.Contains(x.TransactionId)).ToList();
        if (remote.Count == 0)
            return BaseResponse<int>.Success(0, "Không có giao dịch mới");

        var codesByTransaction = remote.ToDictionary(x => x.TransactionId, x =>
        {
            var normalized = Regex.Replace(x.Content ?? string.Empty, "[^A-Za-z0-9]", "").ToUpperInvariant();
            return Regex.Matches(normalized, @"(?=(EMF\d{12}[A-Z0-9]{4}))").Select(m => m.Groups[1].Value).Distinct().ToList();
        });
        var allCodes = codesByTransaction.Values.SelectMany(x => x).Distinct().ToList();
        var orders = allCodes.Count == 0
            ? new Dictionary<string, long>()
            : (await _unitOfWork.GetRepository<Order>().Query().AsNoTracking()
                .Where(x => x.StoreRefCode == store.RefCode && !x.IsDelete && allCodes.Contains(x.OrderCode.Replace("-", "").ToUpper()))
                .Select(x => new { Code = x.OrderCode.Replace("-", "").ToUpper(), x.Id })
                .ToListAsync())
                .GroupBy(x => x.Code).Where(g => g.Count() == 1).ToDictionary(g => g.Key, g => g.First().Id);

        foreach (var item in remote)
        {
            var matched = codesByTransaction[item.TransactionId].Where(orders.ContainsKey).Select(c => orders[c]).Distinct().ToList();

            await repoTransaction.AddAsync(new SePayTransaction
            {
                StoreRefCode = store.RefCode,
                TransactionId = item.TransactionId,
                Gateway = item.Gateway,
                AccountNumber = item.AccountNumber,
                Amount = item.Amount,
                Content = item.Content,
                ReferenceCode = item.ReferenceCode,
                TransactionDate = DateTime.SpecifyKind(item.TransactionDate, DateTimeKind.Unspecified),
                OrderId = matched.Count == 1 ? matched[0] : null,
                Status = SePayTransactionStatus.Unmatched,
                Note = "Đồng bộ từ SePay, chưa tự xác nhận đơn"
            });
        }

        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return BaseResponse<int>.Fail("Có giao dịch vừa được SePay báo về cùng lúc, vui lòng đồng bộ lại");
        }

        _cache.Remove($"sepay-{store.RefCode}");

        return BaseResponse<int>.Success(remote.Count, $"Đã đồng bộ {remote.Count} giao dịch");
    }

    public async Task<string?> GetStoreByAuthorizationAsync(string? authorization)
    {
        if (authorization is null || !authorization.StartsWith(AuthorizationPrefix, StringComparison.OrdinalIgnoreCase))
            return null;

        var key = authorization[AuthorizationPrefix.Length..].Trim();

        return key == string.Empty
            ? null
            : (await _unitOfWork.GetRepository<SePayLink>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.ApiKey == key))?.StoreRefCode;
    }

    public async Task HandleNotificationAsync(string storeRefCode, SePayNotificationDto notification)
    {
        var repoTransaction = _unitOfWork.GetRepository<SePayTransaction>();

        await _unitOfWork.GetRepository<SePayLink>().Query()
            .Where(x => x.StoreRefCode == storeRefCode)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastReceivedAt, DateTimeHelper.VnNow));

        if (!string.Equals(notification.TransferType, "in", StringComparison.OrdinalIgnoreCase) || notification.Amount <= 0)
            return;

        var existing = await repoTransaction.Query().AsNoTracking()
            .Where(x => x.StoreRefCode == storeRefCode && x.TransactionId == notification.TransactionId)
            .Select(x => new { x.Id, x.OrderId, x.Status })
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            // SePay gọi lại giao dịch chưa khớp được đơn thì thử xác nhận lần nữa
            if (existing.Status == SePayTransactionStatus.Unmatched && existing.OrderId != null)
                await ConfirmOrderAsync(existing.Id, existing.OrderId.Value, notification);

            return;
        }

        var normalized = Regex.Replace(notification.Content ?? string.Empty, "[^A-Za-z0-9]", "").ToUpperInvariant();
        var codes = Regex.Matches(normalized, @"(?=(EMF\d{12}[A-Z0-9]{4}))").Select(x => x.Groups[1].Value).Distinct().ToList();

        var orders = codes.Count == 0
            ? new List<Order>()
            : await _unitOfWork.GetRepository<Order>().Query().AsNoTracking()
                .Where(x => x.StoreRefCode == storeRefCode && !x.IsDelete && codes.Contains(x.OrderCode.Replace("-", "").ToUpper()))
                .Take(2)
                .ToListAsync();
        var order = orders.Count == 1 ? orders[0] : null;

        var transaction = new SePayTransaction
        {
            StoreRefCode = storeRefCode,
            TransactionId = notification.TransactionId,
            Gateway = notification.Gateway,
            AccountNumber = notification.AccountNumber,
            Amount = notification.Amount,
            Content = notification.Content,
            ReferenceCode = notification.ReferenceCode,
            TransactionDate = DateTime.TryParse(notification.TransactionDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? DateTime.SpecifyKind(date, DateTimeKind.Unspecified)
                : DateTimeHelper.VnNow,
            RawData = notification.RawData,
            OrderId = order?.Id,
            Status = SePayTransactionStatus.Unmatched,
            Note = orders.Count > 1 ? "Nội dung chứa nhiều mã đơn"
                : order is null ? "Nội dung không có mã đơn của cửa hàng"
                : "Chưa xác nhận được đơn"
        };

        await repoTransaction.AddAsync(transaction);

        try
        {
            await _unitOfWork.SaveChangesAsync();
        }
        catch (DbUpdateException) when (repoTransaction.Query().AsNoTracking().Any(x => x.StoreRefCode == storeRefCode && x.TransactionId == notification.TransactionId))
        {
            return;
        }

        if (order != null)
            await ConfirmOrderAsync(transaction.Id, order.Id, notification);

        await _realtimeNotificationService.SendToStoreGroupAsync(storeRefCode, "BankTransactionReceived", new { transaction.Id, notification.Amount });
    }

    private async Task ConfirmOrderAsync(long transactionId, long orderId, SePayNotificationDto notification)
    {
        var repoTransaction = _unitOfWork.GetRepository<SePayTransaction>();

        try
        {
            await _unitOfWork.BeginTransactionAsync();

            var result = await _orderService.ConfirmBankTransferAsync(orderId, notification.Amount);

            if (!result.IsSuccess)
                await _unitOfWork.RollbackAsync();

            await repoTransaction.Query().Where(x => x.Id == transactionId && x.Status == SePayTransactionStatus.Unmatched).ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, result.IsSuccess ? SePayTransactionStatus.Matched : SePayTransactionStatus.Unmatched)
                .SetProperty(x => x.Note, result.IsSuccess ? null : result.Message));

            if (result.IsSuccess)
                await _unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không tự xác nhận được đơn {OrderId} từ giao dịch {TransactionId}", orderId, notification.TransactionId);
            await _unitOfWork.RollbackAsync();

            var message = ex.GetBaseException().Message;
            var note = "Lỗi khi xác nhận: " + (message.Length > 300 ? message[..300] : message);
            await repoTransaction.Query().Where(x => x.Id == transactionId && x.Status == SePayTransactionStatus.Unmatched).ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Note, note));
        }
    }
}
