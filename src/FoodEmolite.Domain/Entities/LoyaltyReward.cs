using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Quà đổi điểm do đại lý cấu hình. RewardType: FREE_ITEM, BUY_X_GET_Y, DISCOUNT.</summary>
[Table("loyalty_rewards", Schema = "food_emolite")]
public class LoyaltyReward : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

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

    /// <summary>Id món áp dụng, ngăn cách bởi ","; null = mọi món.</summary>
    [Column("store_food_ids")]
    public string? StoreFoodIds { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; }
}
