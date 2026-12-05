using FoodEmolite.Application.DTOs.Order;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface IOrderService
{
    Task<BaseResponse<CreateOrderResponseDto>> CreateAsync(long currentUserId, string refCode, CreateOrderRequestDto request);
    Task<BaseResponse<CreateOrderResponseDto>> CreateGuestAsync(CreateGuestOrderRequestDto request);
    Task<BaseTableResponse<OrderResponseDto>> GetMyOrdersAsync(long currentUserId, int page, int pageSize);

    Task<BaseResponse<OrderResponseDto>> GetDetailAsync(long id, long currentUserId);

    /// <summary>
    /// Chi tiết đơn hàng cho đại lý — lọc theo cửa hàng do currentUserId sở hữu (Store.OwnerAccountId), không phải CustomerAccountId.
    /// Không dùng claim "ref_code" trên JWT vì đó là RefCode của account, không phải RefCode của cửa hàng.
    /// </summary>
    Task<BaseResponse<OrderResponseDto>> GetDetailByStoreAsync(long id, long currentUserId);

    Task<BaseTableResponse<OrderResponseDto>> GetByStoreRefCodeAsync(long currentUserId, BaseSearchRequest<OrderSearchRequest> request);

    /// <summary>Ngân hàng báo nhận tiền đúng mã đơn: đúng số tiền và đơn chuyển khoản chưa thanh toán thì xác nhận.</summary>
    Task<BaseResponse<string>> ConfirmBankTransferAsync(long orderId, decimal amount);

    Task<BaseResponse<string>> UpdatePaymentStatusAsync(long id, long currentUserId, string refCode, UpdatePaymentStatusRequestDto request);

    Task<BaseResponse<string>> UpdatePayLaterPriceAsync(long id, long currentUserId, UpdatePayLaterPriceRequestDto request);

    Task<BaseResponse<string>> CancelAsync(long id, long currentUserId, string refCode, bool refundToWallet, string? reason);

    Task<BaseResponse<CancelOrderImpactDto>> GetCancelImpactAsync(long id, long currentUserId);

    Task<BaseResponse<WalletChargeInfoDto>> GetWalletChargeInfoAsync(long currentUserId, string customerRefCode, bool isGuest, string? keyword);

    /// <summary>Trừ ví khách cho đơn tại quầy đại lý đã trả hộ; tối đa bằng số tiền cửa hàng từng hoàn vào ví khách.</summary>
    Task<BaseResponse<string>> ChargeCustomerWalletAsync(long currentUserId, string refCode, string customerRefCode, bool isGuest, long orderId);

    Task<BaseTableResponse<OrderResponseDto>> GetGuestOrdersAsync(string deviceId, int page, int pageSize);

    Task<BaseResponse<CustomerOrderSummaryDto>> GetMyOrderSummaryAsync(long currentUserId);

    Task<BaseResponse<CustomerOrderSummaryDto>> GetGuestOrderSummaryAsync(string deviceId);

    Task<BaseResponse<string>> CancelByCustomerAsync(long id, long currentUserId);

    Task<BaseResponse<string>> CancelByGuestAsync(long id, string deviceId);


    Task<BaseResponse<string>> GetPaymentStatusAsync(string orderCode);

    Task<BaseResponse<string?>> CheckPendingOrderAsync(string deviceId);
}