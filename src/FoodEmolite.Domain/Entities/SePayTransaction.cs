using FoodEmolite.Domain.Enums;
using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

[Table("sepay_transactions", Schema = "food_emolite")]
public class SePayTransaction : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("transaction_id")]
    public string TransactionId { get; set; } = string.Empty;

    [Column("gateway")]
    public string? Gateway { get; set; }

    [Column("account_number")]
    public string? AccountNumber { get; set; }

    [Column("amount", TypeName = "numeric(18,2)")]
    public decimal Amount { get; set; }

    [Column("content")]
    public string? Content { get; set; }

    [Column("reference_code")]
    public string? ReferenceCode { get; set; }

    [Column("transaction_date")]
    public DateTime TransactionDate { get; set; }

    [Column("raw_data")]
    public string? RawData { get; set; }

    [Column("order_id")]
    public long? OrderId { get; set; }

    [Column("status")]
    public SePayTransactionStatus Status { get; set; }

    [Column("note")]
    public string? Note { get; set; }
}
