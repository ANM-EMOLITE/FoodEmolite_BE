using FoodEmolite.Shared.Common;
using System.Text.Json.Serialization;

namespace FoodEmolite.Domain.Enums;

[JsonConverter(typeof(UpperSnakeCaseEnumConverter))]
public enum StoreBalanceTransactionType : short
{
    /// <summary>Khách trả đơn bằng ví → hệ thống nợ đại lý (+).</summary>
    WalletOrder = 1,
    /// <summary>Hoàn tiền đơn vào ví khách → trừ đại lý (-).</summary>
    WalletRefund = 2,
    /// <summary>Admin chuyển khoản quyết toán cho đại lý (-).</summary>
    Settlement = 3
}
