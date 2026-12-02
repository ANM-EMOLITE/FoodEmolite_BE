using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum WalletTopupStatus : short
{
    Pending = 1,
    Approved = 2,
    Cancelled = 3,
    Rejected = 4
}
