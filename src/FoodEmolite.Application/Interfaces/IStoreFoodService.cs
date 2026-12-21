using FoodEmolite.Application.DTOs.StoreFood;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface IStoreFoodService
{
    Task<BaseResponse<string>> CreateAsync(string refCode, CreateStoreFoodRequestDto request);

    Task<BaseResponse<string>> CreateBulkAsync(string refCode, CreateBulkStoreFoodRequestDto request);

    Task<BaseResponse<bool>> CheckProductCodeExistsAsync(string refCode, string productCode, long? excludeId);

    Task<BaseResponse<string>> UpdateAsync(string refCode, long id, UpdateStoreFoodRequestDto request, bool canToggle = true);

    /// <summary>Chỉ ẩn/hiện món, không đụng thông tin khác.</summary>
    Task<BaseResponse<string>> SetAvailabilityAsync(string refCode, long id, bool isAvailable);

    Task<BaseResponse<string>> DeleteAsync(string refCode, long id);

    Task<BaseTableResponse<StoreFoodResponseDto>> GetByStoreRefCodeAsync(BaseSearchRequest<GetStoreFoodsRequest> request, long? currentUserId = null);

    Task<BaseResponse<StoreFoodResponseDto>> GetDetailAsync(long id, long? currentUserId = null);
}