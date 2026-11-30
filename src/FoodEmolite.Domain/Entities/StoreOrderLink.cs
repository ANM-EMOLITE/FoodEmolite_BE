using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>
/// Link đặt món đại lý tạo ở Cài đặt → mã ngẫu nhiên, chỉ dùng cho 1 cửa hàng, có thời hạn và có thể tạm dừng.
/// </summary>
[Table("store_order_links", Schema = "food_emolite")]
public class StoreOrderLink : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("code")]
    public string Code { get; set; } = string.Empty;

    [Column("name")]
    public string? Name { get; set; }

    /// <summary>ACTIVE | PAUSED | EXPIRED (hết hạn tự động) | ENDED (đại lý kết thúc).</summary>
    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    [Column("duration_minutes")]
    public int DurationMinutes { get; set; }

    [Column("expires_at")]
    public DateTime ExpiresAt { get; set; }

    [Column("paused_at")]
    public DateTime? PausedAt { get; set; }

    [Column("ended_at")]
    public DateTime? EndedAt { get; set; }

    [Column("ended_automatically")]
    public bool EndedAutomatically { get; set; }
}
