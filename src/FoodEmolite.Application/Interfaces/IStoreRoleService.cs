using FoodEmolite.Application.DTOs.Staff;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface IStoreRoleService
{
    Task<BaseResponse<List<StoreRoleResponseDto>>> GetAllAsync(long currentUserId);
    Task<BaseResponse<StoreRoleResponseDto>> GetDetailAsync(long currentUserId, long id);
    Task<BaseResponse<string>> CreateAsync(long currentUserId, string refCode, SaveStoreRoleRequestDto request);
    Task<BaseResponse<string>> UpdateAsync(long currentUserId, long id, SaveStoreRoleRequestDto request);
    Task<BaseResponse<string>> DeleteAsync(long currentUserId, long id);
}
