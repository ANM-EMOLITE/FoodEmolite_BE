using FoodEmolite.Application.DTOs.Staff;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface IStoreStaffService
{
    Task<BaseTableResponse<StoreStaffResponseDto>> SearchAsync(long currentUserId, BaseSearchRequest<StoreStaffSearchRequest> request);
    Task<BaseResponse<StoreStaffResponseDto>> GetDetailAsync(long currentUserId, long id);
    Task<BaseResponse<string>> CreateAsync(long currentUserId, SaveStoreStaffRequestDto request);
    Task<BaseResponse<string>> UpdateAsync(long currentUserId, long id, SaveStoreStaffRequestDto request);
    Task<BaseResponse<string>> DeleteAsync(long currentUserId, long id);
}
