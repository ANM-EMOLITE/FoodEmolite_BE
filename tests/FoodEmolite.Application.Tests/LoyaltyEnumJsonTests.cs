using System.Text.Json;
using FoodEmolite.Domain.Enums;

namespace FoodEmolite.Application.Tests;

public class LoyaltyEnumJsonTests
{
    [Theory]
    [InlineData(LoyaltyRewardType.FreeItem, "\"FREE_ITEM\"")]
    [InlineData(LoyaltyRewardType.BuyXGetY, "\"BUY_X_GET_Y\"")]
    [InlineData(LoyaltyRewardType.Discount, "\"DISCOUNT\"")]
    public void Reward_type_keeps_fe_json_values(LoyaltyRewardType value, string json)
    {
        Assert.Equal(json, JsonSerializer.Serialize(value));
        Assert.Equal(value, JsonSerializer.Deserialize<LoyaltyRewardType>(json));
    }

    [Theory]
    [InlineData(LoyaltyTransactionType.Order, "\"ORDER\"")]
    [InlineData(LoyaltyTransactionType.Review, "\"REVIEW\"")]
    [InlineData(LoyaltyTransactionType.Redeem, "\"REDEEM\"")]
    public void Transaction_type_keeps_fe_json_values(LoyaltyTransactionType value, string json)
    {
        Assert.Equal(json, JsonSerializer.Serialize(value));
    }
}
