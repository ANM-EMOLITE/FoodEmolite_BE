using FoodEmolite.Application.DTOs.Store;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface IStoreService
{
    Task<BaseResponse<string>> CreateAsync(
        long currentUserId,
        CreateStoreRequestDto request);

    Task<BaseResponse<string>> UpdateAsync(
        long id,
        long currentUserId,
        UpdateStoreRequestDto request);

    Task<BaseResponse<string>> SetApprovalAsync(long id, long currentUserId, bool isApproved);

    Task<BaseResponse<string>> DeleteAsync(
        long id,
        long currentUserId);

    Task<BaseTableResponse<StoreResponseDto>> GetAllAsync(
        int page,
        int pageSize,
        string? keyword = null,
        bool? isActive = null);

    Task<BaseResponse<StoreResponseDto>> GetDetailAsync(long id);

    Task<BaseResponse<StoreResponseDto>> GetByRefCodeAsync(string refCode);

    Task<BaseResponse<string>> UpdateMyPaymentMethodsAsync(long currentUserId, UpdateStorePaymentMethodsRequestDto request);

    /// <summary>Đại lý có cửa hàng bị ẩn gửi yêu cầu mở lại — gửi mail cho admin, giới hạn 1 lần / 30 phút.</summary>
    Task<BaseResponse<string>> RequestReopenAsync(long currentUserId, StoreReopenRequestDto request);
}