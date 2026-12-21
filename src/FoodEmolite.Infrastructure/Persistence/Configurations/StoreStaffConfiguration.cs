using FoodEmolite.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodEmolite.Infrastructure.Persistence.Configurations;

public class StoreRoleConfiguration : IEntityTypeConfiguration<StoreRole>
{
    public void Configure(EntityTypeBuilder<StoreRole> builder)
    {
        builder.Property(x => x.RoleName).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(255);
        // Mỗi cửa hàng chỉ có một bản của từng vai trò cố định.
        builder.HasIndex(x => new { x.StoreRefCode, x.FixedCode }).IsUnique();
    }
}

public class StoreStaffConfiguration : IEntityTypeConfiguration<StoreStaff>
{
    public void Configure(EntityTypeBuilder<StoreStaff> builder)
    {
        builder.HasIndex(x => x.AccountId).IsUnique();
        builder.HasIndex(x => new { x.StoreRefCode, x.StaffCode }).IsUnique();
        builder.HasIndex(x => x.RoleId);
    }
}
