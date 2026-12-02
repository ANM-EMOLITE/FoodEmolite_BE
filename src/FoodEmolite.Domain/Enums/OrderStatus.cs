using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum OrderStatus : short
{
    Unpaid = 1,
    Paid = 2,
    Cancelled = 3,
    Refunded = 4
}
