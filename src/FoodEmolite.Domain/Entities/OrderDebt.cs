using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Ghi nợ theo đơn: cửa hàng nợ khách (huỷ đơn đã trả, không hoàn ví) hoặc khách nợ cửa hàng (quá 24h chưa trả).</summary>
[Table("order_debts", Schema = "food_emolite")]
public class OrderDebt : BaseEntity
{
    [Column("order_id")]
    public long OrderId { get; set; }

    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("type")]
    public OrderDebtType Type { get; set; }

    [Column("status")]
    public OrderDebtStatus Status { get; set; } = OrderDebtStatus.Open;

    [Column("amount", TypeName = "numeric(18,2)")]
    public decimal Amount { get; set; }

    [Column("resolve_method")]
    public OrderDebtResolveMethod? ResolveMethod { get; set; }

    [Column("resolved_at")]
    public DateTime? ResolvedAt { get; set; }

    [Column("note")]
    public string? Note { get; set; }
}
