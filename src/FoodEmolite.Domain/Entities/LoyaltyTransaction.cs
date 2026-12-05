using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Sổ cộng/trừ điểm. Type: ORDER, REVIEW, REDEEM. Điểm hiện có = tổng Points.</summary>
[Table("loyalty_transactions", Schema = "food_emolite")]
public class LoyaltyTransaction : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("customer_account_id")]
    public long? CustomerAccountId { get; set; }

    [Column("customer_id")]
    public long? CustomerId { get; set; }

    [Column("points")]
    public int Points { get; set; }

    [Column("type")]
    [MaxLength(20)]
    public string Type { get; set; } = string.Empty;

    [Column("order_id")]
    public long? OrderId { get; set; }

    [Column("voucher_id")]
    public long? VoucherId { get; set; }

    [Column("note")]
    [MaxLength(255)]
    public string? Note { get; set; }
}
