using FoodEmolite.Application.DTOs.SePay;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface ISePayService
{
    Task<BaseResponse<SePayStatusDto>> GetStatusAsync(long currentUserId);

    /// <summary>Tạo khoá webhook mới cho cửa hàng, khoá cũ mất hiệu lực.</summary>
    Task<BaseResponse<SePayStatusDto>> GenerateKeyAsync(long currentUserId);

    /// <summary>Lưu API Token SePay để lấy danh sách giao dịch; để trống là gỡ token.</summary>
    Task<BaseResponse<string>> SaveApiTokenAsync(long currentUserId, SaveSePayTokenRequestDto request);

    Task<BaseResponse<string>> DisconnectAsync(long currentUserId);

    Task<BaseResponse<BaseTableResponse<SePayTransactionDto>>> SearchTransactionsAsync(long currentUserId, BaseSearchRequest<SePayTransactionSearchRequest> request);

    Task<BaseResponse<string>> MarkHandledAsync(long currentUserId, long id);

    /// <summary>Lấy lịch sử tiền vào từ SePay, lưu các giao dịch chưa có, không tự xác nhận đơn.</summary>
    Task<BaseResponse<int>> SyncTransactionsAsync(long currentUserId, SyncSePayTransactionsRequestDto request);

    /// <summary>Cửa hàng ứng với header Authorization của webhook, sai khoá thì null.</summary>
    Task<string?> GetStoreByAuthorizationAsync(string? authorization);

    /// <summary>Lưu biến động số dư, đúng nội dung và đúng số tiền thì tự xác nhận đơn.</summary>
    Task HandleNotificationAsync(string storeRefCode, SePayNotificationDto notification);
}
