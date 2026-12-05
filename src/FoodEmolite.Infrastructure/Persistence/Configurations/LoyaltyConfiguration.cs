using FoodEmolite.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodEmolite.Infrastructure.Persistence.Configurations;

public class LoyaltySettingConfiguration : IEntityTypeConfiguration<LoyaltySetting>
{
    public void Configure(EntityTypeBuilder<LoyaltySetting> builder)
    {
        builder.HasIndex(x => x.StoreRefCode).IsUnique();
    }
}

public class LoyaltyRewardConfiguration : IEntityTypeConfiguration<LoyaltyReward>
{
    public void Configure(EntityTypeBuilder<LoyaltyReward> builder)
    {
        builder.HasIndex(x => x.StoreRefCode);
    }
}

public class LoyaltyVoucherConfiguration : IEntityTypeConfiguration<LoyaltyVoucher>
{
    public void Configure(EntityTypeBuilder<LoyaltyVoucher> builder)
    {
        builder.HasIndex(x => new { x.StoreRefCode, x.CustomerAccountId });
        builder.HasIndex(x => new { x.StoreRefCode, x.CustomerId });
        builder.HasIndex(x => x.UsedOrderId);
    }
}

public class LoyaltyTransactionConfiguration : IEntityTypeConfiguration<LoyaltyTransaction>
{
    public void Configure(EntityTypeBuilder<LoyaltyTransaction> builder)
    {
        builder.HasIndex(x => new { x.StoreRefCode, x.CustomerAccountId });
        builder.HasIndex(x => new { x.StoreRefCode, x.CustomerId });
        builder.HasIndex(x => x.OrderId);
    }
}
