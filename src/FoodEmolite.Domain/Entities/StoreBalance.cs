using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Số tiền hệ thống đang nợ đại lý (đơn trả bằng ví); âm = đại lý nợ hệ thống (đã hoàn vào ví khách).</summary>
[Table("store_balances", Schema = "food_emolite")]
public class StoreBalance : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("balance", TypeName = "numeric(18,2)")]
    public decimal Balance { get; set; }
}

[Table("store_balance_transactions", Schema = "food_emolite")]
public class StoreBalanceTransaction : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("type")]
    public StoreBalanceTransactionType Type { get; set; }

    [Column("amount", TypeName = "numeric(18,2)")]
    public decimal Amount { get; set; }

    [Column("balance_after", TypeName = "numeric(18,2)")]
    public decimal BalanceAfter { get; set; }

    [Column("order_id")]
    public long? OrderId { get; set; }

    [Column("note")]
    public string? Note { get; set; }
}
