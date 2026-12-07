using FoodEmolite.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodEmolite.Infrastructure.Persistence.Configurations;

public class MonthlyRevenueReportConfiguration : IEntityTypeConfiguration<MonthlyRevenueReport>
{
    public void Configure(EntityTypeBuilder<MonthlyRevenueReport> builder)
    {
        builder.HasIndex(x => new { x.StoreRefCode, x.ReportMonth }).IsUnique();
    }
}
