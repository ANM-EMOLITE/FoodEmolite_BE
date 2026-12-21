using FoodEmolite.Application.DTOs.StoreFinance;
using FoodEmolite.Application.Helpers;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Domain.Interfaces;
using FoodEmolite.Shared.Common;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;
using Microsoft.EntityFrameworkCore;

namespace FoodEmolite.Application.Services;

public class StoreFinanceService : IStoreFinanceService
{
    private static readonly TimeSpan CustomerDebtAfter = TimeSpan.FromHours(24);

    private readonly IUnitOfWork _unitOfWork;
    private readonly IWalletService _walletService;
    private readonly IActivityLogService _activityLogService;

    public StoreFinanceService(IUnitOfWork unitOfWork, IWalletService walletService, IActivityLogService activityLogService)
    {
        _unitOfWork = unitOfWork;
        _walletService = walletService;
        _activityLogService = activityLogService;
    }

    public async Task<bool> ChangeBalanceAsync(string storeRefCode, StoreBalanceTransactionType type, decimal amount, long? orderId, string? note, long? actorId)
    {
        var repoBalance = _unitOfWork.GetRepository<StoreBalance>();
        var now = DateTimeHelper.VnNow;

        if (!await repoBalance.AnyAsync(x => x.StoreRefCode == storeRefCode))
        {
            await repoBalance.AddAsync(new StoreBalance { StoreRefCode = storeRefCode, Balance = 0, CreatedAt = now });
            await _unitOfWork.SaveChangesAsync();
        }

        var target = repoBalance.Query().Where(x => x.StoreRefCode == storeRefCode);

        if (type == StoreBalanceTransactionType.Settlement)
            target = target.Where(x => x.Balance + amount >= 0);
        else if (type == StoreBalanceTransactionType.Collection)
            target = target.Where(x => x.Balance + amount <= 0);
        else if (type == StoreBalanceTransactionType.WalletRefund || (type == StoreBalanceTransactionType.PaymentVoucher && amount < 0))
        {
            var minBalance = -((await _walletService.GetSettingsAsync()).Data?.StoreNegativeLimit ?? 0);
            target = target.Where(x => x.Balance + amount >= minBalance);
        }

        var affected = await target.ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Balance, x => x.Balance + amount)
            .SetProperty(x => x.UpdatedAt, now));

        if (affected == 0)
            return false;

        var balanceAfter = await repoBalance.Query().AsNoTracking()
            .Where(x => x.StoreRefCode == storeRefCode)
            .Select(x => x.Balance)
            .FirstAsync();

        await _unitOfWork.GetRepository<StoreBalanceTransaction>().AddAsync(new StoreBalanceTransaction
        {
            StoreRefCode = storeRefCode,
            Type = type,
            Amount = amount,
            BalanceAfter = balanceAfter,
            OrderId = orderId,
            Note = note,
            CreatedAt = now,
            CreatedBy = actorId
        });
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<decimal> GetWalletRemainingAsync(long walletId, string storeRefCode, long? accountId, long? customerId)
    {
        var refunded = await (
            from transaction in _unitOfWork.GetRepository<WalletTransaction>().Query().AsNoTracking()
            join o in _unitOfWork.GetRepository<Order>().Query().AsNoTracking() on transaction.OrderId equals o.Id
            where transaction.WalletId == walletId
                && o.StoreRefCode == storeRefCode
                && (transaction.Type == WalletTransactionType.Refund
                    || (transaction.Type == WalletTransactionType.Payment && o.OrderSource == OrderSource.Pos))
            select transaction.Amount).SumAsync();

        var paidOut = await _unitOfWork.GetRepository<PaymentVoucher>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == storeRefCode
                        && x.Type == PaymentVoucherType.Payment
                        && x.Status == PaymentVoucherStatus.Completed
                        && (accountId != null ? x.CustomerAccountId == accountId : x.CustomerAccountId == null && x.CustomerId == customerId))
            .SumAsync(x => x.Amount);

        return refunded + paidOut;
    }

    public async Task OpenStoreOwesDebtAsync(Order order, string? note)
    {
        if (order.TotalAmount <= 0)
            return;

        var repoDebt = _unitOfWork.GetRepository<OrderDebt>();
        if (await repoDebt.AnyAsync(x => x.OrderId == order.Id && x.Type == OrderDebtType.StoreOwes && x.Status == OrderDebtStatus.Open))
            return;

        await repoDebt.AddAsync(new OrderDebt
        {
            OrderId = order.Id,
            StoreRefCode = order.StoreRefCode,
            Type = OrderDebtType.StoreOwes,
            Status = OrderDebtStatus.Open,
            Amount = order.TotalAmount,
            Note = note,
            CreatedAt = DateTimeHelper.VnNow
        });
        await _unitOfWork.SaveChangesAsync();
    }

    public Task ResolveCustomerOwesAsync(Order order, long? actorId)
        => CloseCustomerOwesAsync(order, actorId, OrderDebtStatus.Resolved, OrderDebtResolveMethod.OrderPaid, "Đơn đã được xác nhận thanh toán");

    public Task VoidCustomerOwesAsync(Order order, long? actorId)
        => CloseCustomerOwesAsync(order, actorId, OrderDebtStatus.Voided, null, "Đơn đã bị huỷ");

    private async Task CloseCustomerOwesAsync(Order order, long? actorId, OrderDebtStatus status, OrderDebtResolveMethod? method, string note)
    {
        var now = DateTimeHelper.VnNow;
        var affected = await _unitOfWork.GetRepository<OrderDebt>().Query()
            .Where(x => x.OrderId == order.Id && x.Type == OrderDebtType.CustomerOwes && x.Status == OrderDebtStatus.Open)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.ResolveMethod, method)
                .SetProperty(x => x.ResolvedAt, now)
                .SetProperty(x => x.Note, note)
                .SetProperty(x => x.UpdatedAt, now)
                .SetProperty(x => x.UpdatedBy, actorId));

        if (affected > 0)
            await _activityLogService.LogAgentActionAsync(actorId, null,
                status == OrderDebtStatus.Resolved ? "RESOLVE_CUSTOMER_DEBT" : "VOID_CUSTOMER_DEBT",
                $"{(status == OrderDebtStatus.Resolved ? "Xoá" : "Huỷ")} ghi nợ khách phải trả của đơn \"{order.OrderCode}\" ({order.TotalAmount:N0}đ): {note.ToLower()}",
                order.StoreRefCode, "ORDER", order.Id);
    }

    public async Task OpenOverdueCustomerDebtsAsync()
    {
        var now = DateTimeHelper.VnNow;
        var dueBefore = now - CustomerDebtAfter;
        var repoDebt = _unitOfWork.GetRepository<OrderDebt>();

        var orders = await _unitOfWork.GetRepository<Order>().Query().AsNoTracking()
            .Where(o => !o.IsDelete
                        && o.OrderStatus == OrderStatus.Unpaid
                        && o.TotalAmount > 0
                        && o.CreatedAt <= dueBefore
                        && !repoDebt.Query().Any(d => d.OrderId == o.Id && d.Type == OrderDebtType.CustomerOwes))
            .Select(o => new { o.Id, o.OrderCode, o.StoreRefCode, o.TotalAmount })
            .Take(500)
            .ToListAsync();

        if (orders.Count == 0)
            return;

        foreach (var o in orders)
        {
            await repoDebt.AddAsync(new OrderDebt
            {
                OrderId = o.Id,
                StoreRefCode = o.StoreRefCode,
                Type = OrderDebtType.CustomerOwes,
                Status = OrderDebtStatus.Open,
                Amount = o.TotalAmount,
                Note = "Quá 24 giờ chưa thanh toán",
                CreatedAt = now
            });
        }

        await _unitOfWork.SaveChangesAsync();

        foreach (var o in orders)
            await _activityLogService.LogAsync("System", null, "Hệ thống", "OPEN_CUSTOMER_DEBT",
                $"Ghi nợ khách phải trả đơn \"{o.OrderCode}\" ({o.TotalAmount:N0}đ) — quá 24 giờ chưa thanh toán",
                o.StoreRefCode, "ORDER", o.Id);
    }

    public Task<bool> HasOpenCustomerDebtAsync(long orderId)
        => _unitOfWork.GetRepository<OrderDebt>().AnyAsync(x =>
            x.OrderId == orderId &&
            x.Type == OrderDebtType.CustomerOwes &&
            x.Status == OrderDebtStatus.Open);

    public async Task<BaseResponse<StoreBalanceSummaryDto>> GetMyBalanceAsync(long currentUserId)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<StoreBalanceSummaryDto>.Fail("Store not found");

        var balance = await _unitOfWork.GetRepository<StoreBalance>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode)
            .Select(x => x.Balance)
            .FirstOrDefaultAsync();

        var totals = await _unitOfWork.GetRepository<StoreBalanceTransaction>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode)
            .GroupBy(x => x.Type)
            .Select(g => new { Type = g.Key, Sum = g.Sum(x => x.Amount), Last = g.Max(x => x.CreatedAt) })
            .ToListAsync();

        var settled = totals.FirstOrDefault(x => x.Type == StoreBalanceTransactionType.Settlement);

        return BaseResponse<StoreBalanceSummaryDto>.Success(new StoreBalanceSummaryDto
        {
            Balance = balance,
            TotalWalletOrders = totals.FirstOrDefault(x => x.Type == StoreBalanceTransactionType.WalletOrder)?.Sum ?? 0,
            TotalWalletRefunds = -(totals.FirstOrDefault(x => x.Type == StoreBalanceTransactionType.WalletRefund)?.Sum ?? 0),
            TotalSettled = -(settled?.Sum ?? 0),
            TotalCollected = totals.FirstOrDefault(x => x.Type == StoreBalanceTransactionType.Collection)?.Sum ?? 0,
            LastSettledAt = settled?.Last
        });
    }

    public async Task<BaseTableResponse<StoreBalanceTransactionDto>> SearchMyBalanceTransactionsAsync(long currentUserId, BaseSearchRequest<StoreBalanceTransactionSearchRequest> request)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return new BaseTableResponse<StoreBalanceTransactionDto> { Items = new List<StoreBalanceTransactionDto>(), Page = 1, PageSize = request.PageSize };

        request.SearchParams ??= new StoreBalanceTransactionSearchRequest();
        request.SearchParams.StoreRefCode = store.RefCode;
        return await SearchStoreBalanceTransactionsAsync(request);
    }

    public async Task<BaseTableResponse<OrderDebtDto>> SearchMyDebtsAsync(long currentUserId, BaseSearchRequest<OrderDebtSearchRequest> request)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 10 : request.PageSize;

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return new BaseTableResponse<OrderDebtDto> { Items = new List<OrderDebtDto>(), Page = page, PageSize = pageSize };

        var p = request.SearchParams;
        var repoProfile = _unitOfWork.GetRepository<AccountProfile>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();

        var query =
            from d in _unitOfWork.GetRepository<OrderDebt>().Query().AsNoTracking()
            join o in _unitOfWork.GetRepository<Order>().Query().AsNoTracking() on d.OrderId equals o.Id
            where d.StoreRefCode == store.RefCode
            select new OrderDebtDto
            {
                Id = d.Id,
                OrderId = o.Id,
                OrderCode = o.OrderCode,
                OrderDate = o.CreatedAt,
                PaymentMethod = o.PaymentMethod,
                Type = d.Type,
                Status = d.Status,
                Amount = d.Amount,
                CustomerName = o.OrderSource == OrderSource.Pos && o.PaymentMethod != "WALLET"
                    ? "Khách tại quầy"
                    : o.CustomerAccountId != null
                        ? repoProfile.Query().Where(x => x.AccountId == o.CustomerAccountId).Select(x => x.FullName).FirstOrDefault() ?? "Khách hàng"
                        : repoCustomer.Query().Where(x => x.Id == o.CustomerId).Select(x => x.CustomerName).FirstOrDefault() ?? "Khách vãng lai",
                CanRefundToWallet = (o.OrderSource != OrderSource.Pos || o.PaymentMethod == "WALLET") && (o.CustomerAccountId != null || o.CustomerId != null),
                ResolveMethod = d.ResolveMethod,
                ResolvedAt = d.ResolvedAt,
                Note = d.Note,
                CreatedAt = d.CreatedAt
            };

        if (p?.Type != null)
            query = query.Where(x => x.Type == p.Type);

        if (p?.Status != null)
            query = query.Where(x => x.Status == p.Status);

        var keyword = p?.Keyword?.Trim().ToLower();
        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(x => x.OrderCode.ToLower().Contains(keyword) || x.CustomerName.ToLower().Contains(keyword));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.Status == OrderDebtStatus.Open ? 0 : 1)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new BaseTableResponse<OrderDebtDto> { Items = items, Page = page, PageSize = pageSize, TotalRecords = total };
    }

    public async Task<BaseResponse<OrderDebtSummaryDto>> GetMyDebtSummaryAsync(long currentUserId)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<OrderDebtSummaryDto>.Fail("Store not found");

        var groups = await _unitOfWork.GetRepository<OrderDebt>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode && x.Status == OrderDebtStatus.Open)
            .GroupBy(x => x.Type)
            .Select(g => new { Type = g.Key, Count = g.Count(), Sum = g.Sum(x => x.Amount) })
            .ToListAsync();

        var storeOwes = groups.FirstOrDefault(x => x.Type == OrderDebtType.StoreOwes);
        var customerOwes = groups.FirstOrDefault(x => x.Type == OrderDebtType.CustomerOwes);

        return BaseResponse<OrderDebtSummaryDto>.Success(new OrderDebtSummaryDto
        {
            StoreOwesCount = storeOwes?.Count ?? 0,
            StoreOwesAmount = storeOwes?.Sum ?? 0,
            CustomerOwesCount = customerOwes?.Count ?? 0,
            CustomerOwesAmount = customerOwes?.Sum ?? 0
        });
    }

    public async Task<BaseResponse<string>> ResolveStoreOwesAsync(long currentUserId, long debtId, ResolveStoreDebtRequestDto request)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var debt = await _unitOfWork.GetRepository<OrderDebt>().Query().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == debtId && x.StoreRefCode == store.RefCode && x.Type == OrderDebtType.StoreOwes);
        if (debt is null)
            return BaseResponse<string>.Fail("Không tìm thấy ghi nợ");

        var order = await _unitOfWork.GetRepository<Order>().Query().AsNoTracking().FirstAsync(x => x.Id == debt.OrderId);

        if (request.RefundToWallet && ((order.OrderSource == OrderSource.Pos && order.PaymentMethod != "WALLET") || (order.CustomerAccountId == null && order.CustomerId == null)))
            return BaseResponse<string>.Fail("Đơn tại quầy không có ví khách để hoàn tiền");

        var now = DateTimeHelper.VnNow;
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        var method = request.RefundToWallet ? OrderDebtResolveMethod.Wallet : OrderDebtResolveMethod.Manual;

        var affected = await _unitOfWork.GetRepository<OrderDebt>().Query()
            .Where(x => x.Id == debt.Id && x.Status == OrderDebtStatus.Open)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, OrderDebtStatus.Resolved)
                .SetProperty(x => x.ResolveMethod, method)
                .SetProperty(x => x.ResolvedAt, now)
                .SetProperty(x => x.Note, note ?? debt.Note)
                .SetProperty(x => x.UpdatedAt, now)
                .SetProperty(x => x.UpdatedBy, currentUserId));

        if (affected == 0)
            return BaseResponse<string>.Fail("Ghi nợ đã được xử lý trước đó");

        if (request.RefundToWallet)
        {
            var wallet = await _walletService.GetWalletAsync(order.CustomerAccountId, order.CustomerId, true);
            await _walletService.CreditAsync(wallet!.Id, WalletTransactionType.Refund, debt.Amount, order.Id, null, $"Hoàn tiền đơn {order.OrderCode}");

            if (!await ChangeBalanceAsync(store.RefCode, StoreBalanceTransactionType.WalletRefund, -debt.Amount, order.Id, $"Hoàn ví khách đơn {order.OrderCode}", currentUserId))
                return BaseResponse<string>.Fail("Số dư cửa hàng không đủ để hoàn vào ví khách, vui lòng nộp tiền cho hệ thống hoặc trả trực tiếp cho khách");
        }

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "RESOLVE_STORE_DEBT",
            $"Xử lý ghi nợ \"Tôi phải trả\" đơn \"{order.OrderCode}\" ({debt.Amount:N0}đ): "
            + (request.RefundToWallet ? "hoàn tiền vào ví khách" : "đã trả tiền cho khách")
            + (note != null ? $" — {note}" : ""),
            store.RefCode, "ORDER", order.Id);

        return BaseResponse<string>.Success(order.OrderCode, request.RefundToWallet ? "Đã hoàn tiền vào ví khách" : "Đã xác nhận trả tiền cho khách");
    }

    public async Task<BaseTableResponse<AdminStoreBalanceDto>> SearchStoreBalancesAsync(BaseSearchRequest<AdminStoreBalanceSearchRequest> request)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 10 : request.PageSize;
        var p = request.SearchParams;

        var repoProfile = _unitOfWork.GetRepository<AccountProfile>();
        var repoBank = _unitOfWork.GetRepository<BankAccount>();
        var repoTx = _unitOfWork.GetRepository<StoreBalanceTransaction>();

        var query =
            from b in _unitOfWork.GetRepository<StoreBalance>().Query().AsNoTracking()
            join s in _unitOfWork.GetRepository<Store>().Query().AsNoTracking() on b.StoreRefCode equals s.RefCode
            let bank = repoBank.Query().Where(x => x.AccountId == s.OwnerAccountId && x.IsActive).OrderByDescending(x => x.IsDefault).ThenBy(x => x.Id).FirstOrDefault()
            select new AdminStoreBalanceDto
            {
                StoreRefCode = b.StoreRefCode,
                StoreName = s.StoreName,
                OwnerName = repoProfile.Query().Where(x => x.AccountId == s.OwnerAccountId).Select(x => x.FullName).FirstOrDefault(),
                Balance = b.Balance,
                LastSettledAt = repoTx.Query()
                    .Where(x => x.StoreRefCode == b.StoreRefCode && x.Type == StoreBalanceTransactionType.Settlement)
                    .Max(x => (DateTime?)x.CreatedAt),
                BankName = bank != null ? bank.BankName : null,
                BankCode = bank != null ? bank.BankCode : null,
                AccountNumber = bank != null ? bank.AccountNumber : null,
                AccountHolderName = bank != null ? bank.AccountHolderName : null
            };

        if (p?.OnlyPositive == true)
            query = query.Where(x => x.Balance > 0);
        else if (p?.OnlyPositive == false)
            query = query.Where(x => x.Balance < 0);

        var keyword = p?.Keyword?.Trim().ToLower();
        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(x => x.StoreName.ToLower().Contains(keyword) || (x.OwnerName != null && x.OwnerName.ToLower().Contains(keyword)));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.Balance)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new BaseTableResponse<AdminStoreBalanceDto> { Items = items, Page = page, PageSize = pageSize, TotalRecords = total };
    }

    public async Task<BaseTableResponse<StoreBalanceTransactionDto>> SearchStoreBalanceTransactionsAsync(BaseSearchRequest<StoreBalanceTransactionSearchRequest> request)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 10 : request.PageSize;
        var p = request.SearchParams;
        var repoOrder = _unitOfWork.GetRepository<Order>();

        var query = _unitOfWork.GetRepository<StoreBalanceTransaction>().Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(p?.StoreRefCode))
            query = query.Where(x => x.StoreRefCode == p.StoreRefCode);

        if (p?.Type != null)
            query = query.Where(x => x.Type == p.Type);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new StoreBalanceTransactionDto
            {
                Id = x.Id,
                Type = x.Type,
                Amount = x.Amount,
                BalanceAfter = x.BalanceAfter,
                OrderId = x.OrderId,
                OrderCode = repoOrder.Query().Where(o => o.Id == x.OrderId).Select(o => o.OrderCode).FirstOrDefault(),
                Note = x.Note,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();

        return new BaseTableResponse<StoreBalanceTransactionDto> { Items = items, Page = page, PageSize = pageSize, TotalRecords = total };
    }

    public async Task<BaseResponse<string>> SettleAsync(string storeRefCode, SettleStoreBalanceRequestDto request)
    {
        if (request.Amount <= 0)
            return BaseResponse<string>.Fail("Số tiền quyết toán phải lớn hơn 0");

        var store = await _unitOfWork.GetRepository<Store>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.RefCode == storeRefCode);
        if (store is null)
            return BaseResponse<string>.Fail("Không tìm thấy cửa hàng");

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (!await ChangeBalanceAsync(storeRefCode, StoreBalanceTransactionType.Settlement, -request.Amount, null, note ?? "Admin quyết toán", null))
            return BaseResponse<string>.Fail("Số tiền quyết toán vượt quá số dư hệ thống đang nợ cửa hàng");

        await _activityLogService.LogAsync("ADMIN", null, "Admin", "SETTLE_STORE_BALANCE",
            $"Quyết toán {request.Amount:N0}đ cho cửa hàng \"{store.StoreName}\"" + (note != null ? $" — {note}" : ""),
            storeRefCode, "STORE", store.Id);

        return BaseResponse<string>.Success(storeRefCode, "Đã ghi nhận quyết toán");
    }

    public async Task<BaseResponse<string>> CollectAsync(string storeRefCode, SettleStoreBalanceRequestDto request)
    {
        if (request.Amount <= 0)
            return BaseResponse<string>.Fail("Số tiền thu phải lớn hơn 0");

        var store = await _unitOfWork.GetRepository<Store>().Query().AsNoTracking().FirstOrDefaultAsync(x => x.RefCode == storeRefCode);
        if (store is null)
            return BaseResponse<string>.Fail("Không tìm thấy cửa hàng");

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (!await ChangeBalanceAsync(storeRefCode, StoreBalanceTransactionType.Collection, request.Amount, null, note ?? "Đại lý nộp tiền cho hệ thống", null))
            return BaseResponse<string>.Fail("Số tiền thu vượt quá số tiền cửa hàng đang nợ hệ thống");

        await _activityLogService.LogAsync("ADMIN", null, "Admin", "COLLECT_STORE_BALANCE",
            $"Thu {request.Amount:N0}đ từ cửa hàng \"{store.StoreName}\"" + (note != null ? $" — {note}" : ""),
            storeRefCode, "STORE", store.Id);

        return BaseResponse<string>.Success(storeRefCode, "Đã ghi nhận thu tiền");
    }
}
