using FoodEmolite.Application.DTOs.Loyalty;
using FoodEmolite.Domain.Entities;
using FoodEmolite.Shared.Responses;

namespace FoodEmolite.Application.Interfaces;

public interface ILoyaltyService
{
    Task<BaseResponse<LoyaltySettingDto>> GetSettingAsync(long currentUserId);

    Task<BaseResponse<LoyaltySettingDto>> UpdateSettingAsync(long currentUserId, LoyaltySettingDto request);

    Task<BaseResponse<List<LoyaltyRewardDto>>> GetRewardsAsync(long currentUserId);

    Task<BaseResponse<LoyaltyRewardDto>> SaveRewardAsync(long currentUserId, long? id, SaveLoyaltyRewardRequestDto request);

    Task<BaseResponse<string>> DeleteRewardAsync(long currentUserId, long id);

    Task<BaseResponse<CustomerLoyaltyDto>> GetCustomerLoyaltyAsync(long? accountId, string? deviceId, string storeRefCode);

    Task<BaseResponse<string>> RedeemAsync(long? accountId, RedeemLoyaltyRewardRequestDto request);

    Task<(LoyaltyVoucher? Voucher, decimal Discount, string? Error)> ClaimVoucherAsync(
        long? voucherId, string storeRefCode, long? customerAccountId, long? customerId, List<LoyaltyCartLine> lines, decimal totalAmount);

    Task UseVoucherAsync(LoyaltyVoucher voucher, long orderId);

    Task SyncOrderAsync(Order order);

    Task<int> AwardReviewAsync(OrderReview review, bool hasImage);
}
