using FoodEmolite.Shared.Entities;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodEmolite.Domain.Entities;

[Table("monthly_revenue_reports", Schema = "food_emolite")]
public class MonthlyRevenueReport : BaseEntity
{
    [Column("store_ref_code")]
    public string StoreRefCode { get; set; } = string.Empty;

    [Column("report_month")]
    public DateTime ReportMonth { get; set; }

    [Column("sent_to_email")]
    public string? SentToEmail { get; set; }
}
