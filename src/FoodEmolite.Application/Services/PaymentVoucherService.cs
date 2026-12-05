using FoodEmolite.Application.DTOs.PaymentVouchers;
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

public class PaymentVoucherService : IPaymentVoucherService
{
    private const decimal MaxAmount = 50_000_000;
    private const int MaxReasonLength = 255;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IWalletService _walletService;
    private readonly IStoreFinanceService _storeFinanceService;
    private readonly IActivityLogService _activityLogService;

    public PaymentVoucherService(
        IUnitOfWork unitOfWork,
        IWalletService walletService,
        IStoreFinanceService storeFinanceService,
        IActivityLogService activityLogService)
    {
        _unitOfWork = unitOfWork;
        _walletService = walletService;
        _storeFinanceService = storeFinanceService;
        _activityLogService = activityLogService;
    }

    public async Task<BaseTableResponse<PaymentVoucherDto>> SearchAsync(long currentUserId, BaseSearchRequest<PaymentVoucherSearchRequest> request)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var pageSize = request.PageSize <= 0 ? 10 : request.PageSize;

        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return new BaseTableResponse<PaymentVoucherDto> { Items = new List<PaymentVoucherDto>(), Page = page, PageSize = pageSize };

        var p = request.SearchParams;
        var repoAccount = _unitOfWork.GetRepository<Account>();
        var repoProfile =_unitOfWork.GetRepository<AccountProfile>();
        var repoCustomer = _unitOfWork.GetRepository<Customer>();
        var repoOrder = _unitOfWork.GetRepository<Order>();

        var query = _unitOfWork.GetRepository<PaymentVoucher>().Query().AsNoTracking()
            .Where(v => v.StoreRefCode == store.RefCode)
            .Select(v => new PaymentVoucherDto
            {
                Id = v.Id,
                Code = v.Code,
                Type = v.Type,
                Status = v.Status,
                CustomerName = v.CustomerAccountId != null
                    ? repoProfile.Query().Where(x => x.AccountId == v.CustomerAccountId).Select(x => x.FullName).FirstOrDefault()
                      ?? repoAccount.Query().Where(x => x.Id == v.CustomerAccountId).Select(x => x.Username).FirstOrDefault()
                      ?? "Khách hàng"
                    : repoCustomer.Query().Where(x => x.Id == v.CustomerId).Select(x => x.CustomerName).FirstOrDefault() ?? "Khách vãng lai",
                OrderId = v.OrderId,
                OrderCode = repoOrder.Query().Where(x => x.Id == v.OrderId).Select(x => x.OrderCode).FirstOrDefault(),
                Amount = v.Amount,
                Reason = v.Reason,
                CreatedAt = v.CreatedAt,
                CancelledAt = v.CancelledAt
            });

        if (p?.Type != null)
            query = query.Where(x => x.Type == p.Type);

        if (p?.Status != null)
            query = query.Where(x => x.Status == p.Status);

        var keyword = p?.Keyword?.Trim().ToLower();
        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(x => x.Code.ToLower().Contains(keyword)
                                     || x.CustomerName.ToLower().Contains(keyword)
                                     || (x.OrderCode != null && x.OrderCode.ToLower().Contains(keyword)));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new BaseTableResponse<PaymentVoucherDto> { Items = items, Page = page, PageSize = pageSize, TotalRecords = total };
    }

    public async Task<BaseResponse<string>> CreatePaymentAsync(long currentUserId, CreatePaymentVoucherRequestDto request)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        if (request.Amount <= 0 || request.Amount > MaxAmount || request.Amount != Math.Truncate(request.Amount))
            return BaseResponse<string>.Fail($"Số tiền chi phải là số nguyên từ 1đ đến {MaxAmount:N0}đ");

        var reason = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > MaxReasonLength)
            return BaseResponse<string>.Fail($"Vui lòng nhập lý do chi (tối đa {MaxReasonLength} ký tự)");

        long? accountId = null;
        long? customerId = null;
        string? customerName;

        if (request.IsGuest)
        {
            var customer = await _unitOfWork.GetRepository<Customer>().FirstOrDefaultAsync(x => x.RefCode == request.CustomerRefCode);
            customerId = customer?.Id;
            customerName = customer?.CustomerName;
        }
        else
        {
            var account = await _unitOfWork.GetRepository<Account>().FirstOrDefaultAsync(x => x.RefCode == request.CustomerRefCode && x.IsActive && !x.IsDeleted);
            accountId = account?.Id;
            customerName = account is null
                ? null
                : (await _unitOfWork.GetRepository<AccountProfile>().FirstOrDefaultAsync(x => x.AccountId == account.Id))?.FullName ?? account.Username;
        }

        if (accountId is null && customerId is null)
            return BaseResponse<string>.Fail("Không tìm thấy khách hàng");

        if (accountId == currentUserId)
            return BaseResponse<string>.Fail("Không thể chi tiền vào ví của chính mình");

        var customerOrders = _unitOfWork.GetRepository<Order>().Query().AsNoTracking()
            .Where(x => x.StoreRefCode == store.RefCode
                        && (accountId != null ? x.CustomerAccountId == accountId : x.CustomerAccountId == null && x.CustomerId == customerId));

        if (!await customerOrders.AnyAsync())
            return BaseResponse<string>.Fail("Không tìm thấy khách hàng");

        string? orderCode = null;

        if (request.OrderId != null)
        {
            orderCode = await customerOrders.Where(x => x.Id == request.OrderId).Select(x => x.OrderCode).FirstOrDefaultAsync();

            if (orderCode is null)
                return BaseResponse<string>.Fail("Đơn hàng không thuộc khách hàng này");
        }

        var voucher = new PaymentVoucher
        {
            Code = GenerateCode(PaymentVoucherType.Payment),
            StoreRefCode = store.RefCode,
            Type = PaymentVoucherType.Payment,
            CustomerAccountId = accountId,
            CustomerId = customerId,
            OrderId = request.OrderId,
            Amount = request.Amount,
            Reason = reason,
            CreatedAt = DateTimeHelper.VnNow,
            CreatedBy = currentUserId
        };

        await _unitOfWork.GetRepository<PaymentVoucher>().AddAsync(voucher);
        await _unitOfWork.SaveChangesAsync();

        var wallet = await _walletService.GetWalletAsync(accountId, customerId, true);
        await _walletService.CreditAsync(wallet!.Id, WalletTransactionType.PaymentVoucher, voucher.Amount, voucher.OrderId, null, $"{store.StoreName} chi {voucher.Code}: {reason}");

        if (!await _storeFinanceService.ChangeBalanceAsync(store.RefCode, StoreBalanceTransactionType.PaymentVoucher, -voucher.Amount, voucher.OrderId, $"Phiếu chi {voucher.Code}: {reason}", currentUserId))
            return BaseResponse<string>.Fail("Số dư cửa hàng không đủ để chi vào ví khách, vui lòng nộp tiền cho hệ thống hoặc trả trực tiếp cho khách");

        var debtClosed = request.OrderId != null && await _unitOfWork.GetRepository<OrderDebt>().Query()
            .Where(x => x.OrderId == request.OrderId && x.StoreRefCode == store.RefCode && x.Type == OrderDebtType.StoreOwes
                        && x.Status == OrderDebtStatus.Open && x.Amount <= voucher.Amount)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, OrderDebtStatus.Resolved)
                .SetProperty(x => x.ResolveMethod, OrderDebtResolveMethod.Wallet)
                .SetProperty(x => x.ResolvedAt, voucher.CreatedAt)
                .SetProperty(x => x.Note, $"Đã chi vào ví bằng phiếu {voucher.Code}")
                .SetProperty(x => x.UpdatedAt, voucher.CreatedAt)
                .SetProperty(x => x.UpdatedBy, currentUserId)) > 0;

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "CREATE_PAYMENT_VOUCHER",
            $"Tạo phiếu chi \"{voucher.Code}\" {voucher.Amount:N0}đ vào ví khách \"{customerName}\""
            + (orderCode != null ? $", đơn \"{orderCode}\"" : "") + $": {reason}"
            + (debtClosed ? ", đã xử lý ghi nợ của đơn" : ""),
            store.RefCode, "PAYMENT_VOUCHER", voucher.Id);

        return BaseResponse<string>.Success(voucher.Code, $"Đã chi {voucher.Amount:N0}đ vào ví khách");
    }

    public async Task<BaseResponse<string>> CancelPaymentAsync(long currentUserId, long id)
    {
        var store = await _unitOfWork.GetOwnedStoreAsync(currentUserId);
        if (store is null)
            return BaseResponse<string>.Fail("Store not found");

        var repoVoucher = _unitOfWork.GetRepository<PaymentVoucher>();
        var exists = await repoVoucher.AnyAsync(x => x.Id == id && x.StoreRefCode == store.RefCode && x.Type == PaymentVoucherType.Payment);

        if (!exists)
            return BaseResponse<string>.Fail("Không tìm thấy phiếu chi");

        var now = DateTimeHelper.VnNow;
        var affected = await repoVoucher.Query()
            .Where(x => x.Id == id && x.Status == PaymentVoucherStatus.Completed)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, PaymentVoucherStatus.Cancelled)
                .SetProperty(x => x.CancelledAt, now)
                .SetProperty(x => x.UpdatedAt, now)
                .SetProperty(x => x.UpdatedBy, currentUserId));

        if (affected == 0)
            return BaseResponse<string>.Fail("Phiếu chi đã được huỷ trước đó");

        var voucher = await repoVoucher.Query().AsNoTracking().FirstAsync(x => x.Id == id);
        var wallet = await _walletService.GetWalletAsync(voucher.CustomerAccountId, voucher.CustomerId, false);

        if (wallet is null || await _walletService.TryDebitAsync(wallet.Id, voucher.Amount, voucher.OrderId, $"{store.StoreName} huỷ phiếu chi {voucher.Code}", WalletTransactionType.PaymentVoucher) is null)
            return BaseResponse<string>.Fail("Khách đã dùng số tiền này, ví không còn đủ để huỷ phiếu chi");

        if (await _storeFinanceService.GetWalletRemainingAsync(wallet.Id, store.RefCode, voucher.CustomerAccountId, voucher.CustomerId) < 0)
            return BaseResponse<string>.Fail("Số tiền này đã được trừ cho đơn đặt hộ, không thể huỷ phiếu chi");

        await _storeFinanceService.ChangeBalanceAsync(store.RefCode, StoreBalanceTransactionType.PaymentVoucher, voucher.Amount, voucher.OrderId, $"Huỷ phiếu chi {voucher.Code}", currentUserId);

        if (voucher.OrderId != null)
        {
            var debtNote = $"Đã chi vào ví bằng phiếu {voucher.Code}";
            await _unitOfWork.GetRepository<OrderDebt>().Query()
                .Where(x => x.OrderId == voucher.OrderId && x.StoreRefCode == store.RefCode && x.Status == OrderDebtStatus.Resolved && x.Note == debtNote)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, OrderDebtStatus.Open)
                    .SetProperty(x => x.ResolveMethod, (OrderDebtResolveMethod?)null)
                    .SetProperty(x => x.ResolvedAt, (DateTime?)null)
                    .SetProperty(x => x.Note, $"Mở lại do huỷ phiếu chi {voucher.Code}")
                    .SetProperty(x => x.UpdatedAt, now)
                    .SetProperty(x => x.UpdatedBy, currentUserId));
        }

        await _activityLogService.LogAgentActionAsync(currentUserId, null, "CANCEL_PAYMENT_VOUCHER",
            $"Huỷ phiếu chi \"{voucher.Code}\", thu lại {voucher.Amount:N0}đ từ ví khách",
            store.RefCode, "PAYMENT_VOUCHER", voucher.Id);

        return BaseResponse<string>.Success(voucher.Code, "Đã huỷ phiếu chi");
    }

    public static string GenerateCode(PaymentVoucherType type)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var suffix = new string(Enumerable.Range(0, 4).Select(_ => chars[Random.Shared.Next(chars.Length)]).ToArray());

        return $"{(type == PaymentVoucherType.Payment ? "PC" : "PT")}{DateTimeHelper.VnNow:yyMMdd-HHmmss}-{suffix}";
    }
}
