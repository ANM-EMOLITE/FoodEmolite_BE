using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Đánh giá của khách cho 1 đơn hàng đã thanh toán (mỗi đơn 1 lần).</summary>
[Table("order_reviews", Schema = "food_emolite")]
public class OrderReview : BaseEntity
{
    [Column("order_id")]
    public long OrderId { get; set; }

    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("customer_account_id")]
    public long? CustomerAccountId { get; set; }

    [Column("customer_id")]
    public long? CustomerId { get; set; }

    [Column("rating")]
    public short Rating { get; set; }

    /// <summary>Các lý do khách chọn, ngăn cách bởi "|".</summary>
    [Column("reasons")]
    [MaxLength(500)]
    public string? Reasons { get; set; }

    [Column("comment")]
    [MaxLength(500)]
    public string? Comment { get; set; }

    /// <summary>Public id ảnh trên Cloudinary (thư mục REVIEWS), tối đa 3, ngăn cách bởi "|".</summary>
    [Column("image_public_ids")]
    public string? ImagePublicIds { get; set; }
}
