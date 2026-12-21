using FoodEmolite.Application.DTOs.StoreFinance;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

/// <summary>Số dư quyết toán của cửa hàng (tiền đơn trả bằng ví) và ghi nợ theo đơn.</summary>
public interface IStoreFinanceService
{
    /// <summary>False khi quyết toán/thu tiền vượt quá số dư hiện tại hoặc hoàn/chi vào ví khách vượt hạn mức âm; các loại khác luôn thành công.</summary>
    Task<bool> ChangeBalanceAsync(string storeRefCode, StoreBalanceTransactionType type, decimal amount, long? orderId, string? note, long? actorId);

    /// <summary>Tiền cửa hàng từng hoàn/chi vào ví khách, trừ các đơn tại quầy đã trừ ví; âm nghĩa là trừ quá số đã đưa.</summary>
    Task<decimal> GetWalletRemainingAsync(long walletId, string storeRefCode, long? accountId, long? customerId);

    Task OpenStoreOwesDebtAsync(Order order, string? note);

    /// <summary>Đơn được xác nhận thanh toán → nợ "Khách phải trả" của đơn (nếu có) được tất toán.</summary>
    Task ResolveCustomerOwesAsync(Order order, long? actorId);

    /// <summary>Đơn chưa thanh toán bị huỷ → nợ "Khách phải trả" không còn.</summary>
    Task VoidCustomerOwesAsync(Order order, long? actorId);

    /// <summary>Quét đơn quá 24h vẫn chưa thanh toán → mở nợ "Khách phải trả".</summary>
    Task OpenOverdueCustomerDebtsAsync();

    Task<bool> HasOpenCustomerDebtAsync(long orderId);

    Task<BaseResponse<StoreBalanceSummaryDto>> GetMyBalanceAsync(long currentUserId);

    Task<BaseTableResponse<StoreBalanceTransactionDto>> SearchMyBalanceTransactionsAsync(long currentUserId, BaseSearchRequest<StoreBalanceTransactionSearchRequest> request);

    Task<BaseTableResponse<OrderDebtDto>> SearchMyDebtsAsync(long currentUserId, BaseSearchRequest<OrderDebtSearchRequest> request);

    Task<BaseResponse<OrderDebtSummaryDto>> GetMyDebtSummaryAsync(long currentUserId);

    Task<BaseResponse<string>> ResolveStoreOwesAsync(long currentUserId, long debtId, ResolveStoreDebtRequestDto request);

    Task<BaseTableResponse<AdminStoreBalanceDto>> SearchStoreBalancesAsync(BaseSearchRequest<AdminStoreBalanceSearchRequest> request);

    Task<BaseTableResponse<StoreBalanceTransactionDto>> SearchStoreBalanceTransactionsAsync(BaseSearchRequest<StoreBalanceTransactionSearchRequest> request);

    Task<BaseResponse<string>> SettleAsync(string storeRefCode, SettleStoreBalanceRequestDto request);

    /// <summary>Đại lý nộp lại tiền khi số dư âm.</summary>
    Task<BaseResponse<string>> CollectAsync(string storeRefCode, SettleStoreBalanceRequestDto request);
}
