using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Thông báo cho khách (chuông ở trang người dùng): tài khoản theo CustomerAccountId, khách vãng lai theo CustomerId.</summary>
[Table("customer_notifications", Schema = "food_emolite")]
public class CustomerNotification : BaseEntity
{
    [Column("customer_account_id")]
    public long? CustomerAccountId { get; set; }

    [Column("customer_id")]
    public long? CustomerId { get; set; }

    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("store_name")]
    public string? StoreName { get; set; }

    /// <summary>ORDER_CREATED | ORDER_CANCELLED.</summary>
    [Column("type")]
    public string Type { get; set; } = string.Empty;

    [Column("order_id")]
    public long? OrderId { get; set; }

    [Column("order_code")]
    public string? OrderCode { get; set; }

    [Column("total_amount", TypeName = "numeric(18,2)")]
    public decimal? TotalAmount { get; set; }

    [Column("note")]
    public string? Note { get; set; }

    [Column("is_read")]
    public bool IsRead { get; set; }

    [Column("read_at")]
    public DateTime? ReadAt { get; set; }
}
