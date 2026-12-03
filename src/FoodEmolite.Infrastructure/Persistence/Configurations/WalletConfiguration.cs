using FoodEmolite.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodEmolite.Infrastructure.Persistence.Configurations;

public class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.HasIndex(x => x.CustomerAccountId).IsUnique().HasFilter("customer_account_id IS NOT NULL");
        builder.HasIndex(x => x.CustomerId).IsUnique().HasFilter("customer_id IS NOT NULL");
    }
}

public class WalletTransactionConfiguration : IEntityTypeConfiguration<WalletTransaction>
{
    public void Configure(EntityTypeBuilder<WalletTransaction> builder)
    {
        builder.HasIndex(x => new { x.WalletId, x.CreatedAt });
    }
}

public class WalletTopupRequestConfiguration : IEntityTypeConfiguration<WalletTopupRequest>
{
    public void Configure(EntityTypeBuilder<WalletTopupRequest> builder)
    {
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => new { x.Status, x.CreatedAt });
    }
}

public class StoreBalanceConfiguration : IEntityTypeConfiguration<StoreBalance>
{
    public void Configure(EntityTypeBuilder<StoreBalance> builder)
    {
        builder.HasIndex(x => x.StoreRefCode).IsUnique();
    }
}

public class StoreBalanceTransactionConfiguration : IEntityTypeConfiguration<StoreBalanceTransaction>
{
    public void Configure(EntityTypeBuilder<StoreBalanceTransaction> builder)
    {
        builder.HasIndex(x => new { x.StoreRefCode, x.CreatedAt });
    }
}

public class OrderDebtConfiguration : IEntityTypeConfiguration<OrderDebt>
{
    public void Configure(EntityTypeBuilder<OrderDebt> builder)
    {
        builder.HasIndex(x => new { x.StoreRefCode, x.Status, x.Type });
        builder.HasIndex(x => new { x.OrderId, x.Type }).IsUnique().HasFilter("status = 1");
    }
}

public class PaymentVoucherConfiguration : IEntityTypeConfiguration<PaymentVoucher>
{
    public void Configure(EntityTypeBuilder<PaymentVoucher> builder)
    {
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => new { x.StoreRefCode, x.CreatedAt });
        builder.HasIndex(x => x.OrderId);
    }
}

public class SystemSettingConfiguration: IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.HasIndex(x => x.Key).IsUnique();
    }
}
