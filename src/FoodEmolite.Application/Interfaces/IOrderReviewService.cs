using FoodEmolite.Application.DTOs.Review;
using FoodEmolite.Shared.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface IOrderReviewService
{
    Task<BaseResponse<OrderReviewDto>> CreateMyAsync(long currentUserId, CreateOrderReviewRequestDto request);

    Task<BaseResponse<OrderReviewDto>> CreateGuestAsync(CreateOrderReviewRequestDto request);

    Task<BaseResponse<List<OrderReviewDto>>> GetMyByOrdersAsync(long currentUserId, List<long> orderIds);

    Task<BaseResponse<List<OrderReviewDto>>> GetGuestByOrdersAsync(string deviceId, List<long> orderIds);

    Task<BaseTableResponse<OrderReviewDto>> SearchForAgentAsync(long currentUserId, BaseSearchRequest<OrderReviewSearchRequest> request);

    Task<BaseResponse<OrderReviewSummaryDto>> GetAgentSummaryAsync(long currentUserId);

    Task<BaseResponse<OrderReviewDto?>> GetAgentByOrderAsync(long currentUserId, long orderId);
}
