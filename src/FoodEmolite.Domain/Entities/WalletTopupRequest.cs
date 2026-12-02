using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Lệnh nạp ví: khách chuyển khoản vào tài khoản hệ thống với nội dung = Code, admin duyệt thì cộng ví.</summary>
[Table("wallet_topup_requests", Schema = "food_emolite")]
public class WalletTopupRequest : BaseEntity
{
    [Column("wallet_id")]
    public long WalletId { get; set; }

    [Column("code")]
    public string Code { get; set; } = string.Empty;

    [Column("amount", TypeName = "numeric(18,2)")]
    public decimal Amount { get; set; }

    [Column("status")]
    public WalletTopupStatus Status { get; set; } = WalletTopupStatus.Pending;

    [Column("processed_at")]
    public DateTime? ProcessedAt { get; set; }

    [Column("processed_note")]
    public string? ProcessedNote { get; set; }
}
