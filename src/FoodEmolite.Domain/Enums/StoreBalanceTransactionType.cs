using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum StoreBalanceTransactionType : short
{
    WalletOrder = 1,
    WalletRefund = 2,
    Settlement = 3,
    Collection = 4,
    PaymentVoucher = 5
}
