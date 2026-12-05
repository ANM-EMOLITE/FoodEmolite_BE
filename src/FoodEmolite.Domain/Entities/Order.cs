using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

[Table("orders", Schema = "food_emolite")]
public class Order : BaseEntity
{
    [Column("customer_account_id")]
    public long? CustomerAccountId { get; set; }

    [Column("customer_id")]
    public long? CustomerId { get; set; }

    [Column("order_code")]
    public string OrderCode { get; set; }

    [Column("store_ref_code")]
    public string StoreRefCode { get; set; }

    /// <summary>Link đặt món (store_order_links) khách dùng để đặt đơn này, null nếu đặt từ danh sách cửa hàng / POS.</summary>
    [Column("order_link_id")]
    public long? OrderLinkId { get; set; }

    [Column("total_amount")]
    public decimal TotalAmount { get; set; }

    [Column("status")]
    public OrderStatus OrderStatus { get; set; } = OrderStatus.Unpaid;

    // CASH | BANK_TRANSFER
    [Column("payment_method")]
    public string PaymentMethod { get; set; } = "BANK_TRANSFER";

    [Column("note")]
    public string? Note { get; set; }

    [Column("cancel_reason")]
    [MaxLength(255)]
    public string? CancelReason { get; set; }

    [Column("loyalty_voucher_id")]
    public long? LoyaltyVoucherId { get; set; }

    [Column("loyalty_discount", TypeName = "numeric(18,2)")]
    public decimal LoyaltyDiscount { get; set; }

    [Column("is_delete")]
    public bool IsDelete { get; set; }

    // BE tự xác định khi tạo đơn, không nhận từ FE — lưu DB dạng POS | WEB_USER | WEB_GUEST
    [Column("order_source")]
    public OrderSource OrderSource { get; set; } = OrderSource.Pos;

    // Đơn Delivery bắt buộc có SĐT + địa chỉ giao hàng — lưu DB dạng DINE_IN | DELIVERY
    [Column("order_type")]
    public OrderType OrderType { get; set; } = OrderType.DineIn;

    [Column("delivery_phone")]
    public string? DeliveryPhone { get; set; }

    // Lưu kèm tên (không chỉ mã) để đơn cũ vẫn hiển thị đúng nếu danh mục hành chính thay đổi
    [Column("delivery_province_code")]
    public string? DeliveryProvinceCode { get; set; }

    [Column("delivery_province_name")]
    public string? DeliveryProvinceName { get; set; }

    [Column("delivery_ward_code")]
    public string? DeliveryWardCode { get; set; }

    [Column("delivery_ward_name")]
    public string? DeliveryWardName { get; set; }

    // Số nhà, tên đường
    [Column("delivery_street")]
    public string? DeliveryStreet { get; set; }

    [Column("delivery_latitude")]
    public decimal? DeliveryLatitude { get; set; }

    [Column("delivery_longitude")]
    public decimal? DeliveryLongitude { get; set; }
}