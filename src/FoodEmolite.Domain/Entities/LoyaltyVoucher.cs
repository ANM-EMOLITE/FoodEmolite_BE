using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Voucher khách nhận khi đổi điểm; lưu lại điều kiện của quà tại thời điểm đổi. Status: AVAILABLE, USED.</summary>
[Table("loyalty_vouchers", Schema = "food_emolite")]
public class LoyaltyVoucher : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("reward_id")]
    public long RewardId { get; set; }

    [Column("customer_account_id")]
    public long? CustomerAccountId { get; set; }

    [Column("customer_id")]
    public long? CustomerId { get; set; }

    [Column("name")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Column("reward_type")]
    [MaxLength(20)]
    public string RewardType { get; set; } = string.Empty;

    [Column("points_cost")]
    public int PointsCost { get; set; }

    [Column("discount_amount", TypeName = "numeric(18,2)")]
    public decimal? DiscountAmount { get; set; }

    [Column("max_item_price", TypeName = "numeric(18,2)")]
    public decimal? MaxItemPrice { get; set; }

    [Column("buy_quantity")]
    public int? BuyQuantity { get; set; }

    [Column("get_quantity")]
    public int? GetQuantity { get; set; }

    [Column("store_food_ids")]
    public string? StoreFoodIds { get; set; }

    [Column("status")]
    [MaxLength(20)]
    public string Status { get; set; } = string.Empty;

    [Column("used_order_id")]
    public long? UsedOrderId { get; set; }

    [Column("used_at")]
    public DateTime? UsedAt { get; set; }
}
