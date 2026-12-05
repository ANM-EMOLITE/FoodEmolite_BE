using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

[Table("loyalty_settings", Schema = "food_emolite")]
public class LoyaltySetting : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("is_enabled")]
    public bool IsEnabled { get; set; }

    [Column("order_points")]
    public int OrderPoints { get; set; }

    [Column("review_points")]
    public int ReviewPoints { get; set; }

    [Column("review_image_points")]
    public int ReviewImagePoints { get; set; }
}
