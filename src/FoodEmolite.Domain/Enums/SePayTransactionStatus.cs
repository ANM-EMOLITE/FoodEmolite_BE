using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum SePayTransactionStatus : short
{
    Unmatched = 1,
    Matched = 2,
    Handled = 3
}
