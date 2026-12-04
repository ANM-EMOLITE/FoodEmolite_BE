using FoodEmolite.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodEmolite.Infrastructure.Persistence.Configurations;

public class SePayLinkConfiguration : IEntityTypeConfiguration<SePayLink>
{
    public void Configure(EntityTypeBuilder<SePayLink> builder)
    {
        builder.HasIndex(x => x.StoreRefCode).IsUnique();
        builder.HasIndex(x => x.ApiKey).IsUnique();
    }
}

public class SePayTransactionConfiguration : IEntityTypeConfiguration<SePayTransaction>
{
    public void Configure(EntityTypeBuilder<SePayTransaction> builder)
    {
        builder.HasIndex(x => new { x.StoreRefCode, x.TransactionId }).IsUnique();
        builder.HasIndex(x => new { x.StoreRefCode, x.Status });
    }
}
