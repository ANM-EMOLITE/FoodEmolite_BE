using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Phiếu chi vào ví khách (tiền thừa) hoặc phiếu thu từ ví khách (trừ ví đơn đặt hộ); không ảnh hưởng doanh thu.</summary>
[Table("payment_vouchers", Schema = "food_emolite")]
public class PaymentVoucher : BaseEntity
{
    [Column("code")]
    public string Code { get; set; } = string.Empty;

    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("type")]
    public PaymentVoucherType Type { get; set; }

    [Column("status")]
    public PaymentVoucherStatus Status { get; set; } = PaymentVoucherStatus.Completed;

    [Column("customer_account_id")]
    public long? CustomerAccountId { get; set; }

    [Column("customer_id")]
    public long? CustomerId { get; set; }

    [Column("order_id")]
    public long? OrderId { get; set; }

    [Column("amount", TypeName = "numeric(18,2)")]
    public decimal Amount { get; set; }

    [Column("reason")]
    public string Reason { get; set; } = string.Empty;

    [Column("cancelled_at")]
    public DateTime? CancelledAt { get; set; }
}
