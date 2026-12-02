using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

[Table("order_histories", Schema = "food_emolite")]
public class OrderHistory : BaseEntity
{
    [Column("order_id")]
    public long OrderId { get; set; }

    [Column("old_status")]
    public OrderStatus? OldStatus { get; set; }

    [Column("new_status")]
    public OrderStatus NewStatus { get; set; }

    [Column("changed_note")]
    public string? ChangedNote { get; set; }
}
