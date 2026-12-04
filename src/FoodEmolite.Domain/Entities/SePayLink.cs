using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

/// <summary>Khoá webhook để SePay của đại lý báo biến động số dư về cửa hàng.</summary>
[Table("sepay_links", Schema = "food_emolite")]
public class SePayLink : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("api_key")]
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>API Token SePay của đại lý, đã mã hoá.</summary>
    [Column("api_token")]
    public string? ApiToken { get; set; }

    [Column("last_received_at")]
    public DateTime? LastReceivedAt { get; set; }
}
