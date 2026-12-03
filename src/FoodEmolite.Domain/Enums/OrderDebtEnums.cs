using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum OrderDebtType : short
{
    StoreOwes = 1,
    CustomerOwes = 2
}

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum OrderDebtStatus : short
{
    Open = 1,
    Resolved = 2,
    Voided = 3
}

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum OrderDebtResolveMethod : short
{
    Wallet = 1,
    Manual = 2,
    OrderPaid = 3
}
