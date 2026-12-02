using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Biến động số dư ví: nạp (+), hoàn tiền đơn (+), thanh toán đơn (-).</summary>
[Table("wallet_transactions", Schema = "food_emolite")]
public class WalletTransaction : BaseEntity
{
    [Column("wallet_id")]
    public long WalletId { get; set; }

    [Column("type")]
    public WalletTransactionType Type { get; set; }

    [Column("amount", TypeName = "numeric(18,2)")]
    public decimal Amount { get; set; }

    [Column("balance_after", TypeName = "numeric(18,2)")]
    public decimal BalanceAfter { get; set; }

    [Column("order_id")]
    public long? OrderId { get; set; }

    [Column("topup_request_id")]
    public long? TopupRequestId { get; set; }

    [Column("note")]
    public string? Note { get; set; }
}
