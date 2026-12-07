using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum LoyaltyRewardType : short
{
    FreeItem = 1,
    BuyXGetY = 2,
    Discount = 3
}

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum LoyaltyVoucherStatus : short
{
    Available = 1,
    Used = 2
}

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum LoyaltyTransactionType : short
{
    Order = 1,
    Review = 2,
    Redeem = 3
}
