using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum PaymentVoucherType : short
{
    Payment = 1,
    Receipt = 2
}

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum PaymentVoucherStatus : short
{
    Completed = 1,
    Cancelled = 2
}
