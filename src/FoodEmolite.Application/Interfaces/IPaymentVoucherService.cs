using FoodEmolite.Application.DTOs.PaymentVouchers;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface IPaymentVoucherService
{
    Task<BaseTableResponse<PaymentVoucherDto>> SearchAsync(long currentUserId, BaseSearchRequest<PaymentVoucherSearchRequest> request);

    /// <summary>Phiếu chi: cộng ví khách, trừ số dư quyết toán của cửa hàng.</summary>
    Task<BaseResponse<string>> CreatePaymentAsync(long currentUserId, CreatePaymentVoucherRequestDto request);

    /// <summary>Chỉ huỷ được phiếu chi; phiếu thu tự huỷ khi đơn bị huỷ.</summary>
    Task<BaseResponse<string>> CancelPaymentAsync(long currentUserId, long id);
}
