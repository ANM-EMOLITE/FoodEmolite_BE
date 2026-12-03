using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum WalletTransactionType : short
{
    Topup = 1,
    Refund = 2,
    Payment = 3,
    PaymentVoucher = 4
}
