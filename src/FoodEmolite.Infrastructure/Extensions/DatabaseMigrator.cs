using FoodEmolite.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FoodEmolite.Infrastructure.Extensions;

public static class DatabaseMigrator
{
    /// <summary>
    /// Chạy các migration chưa áp dụng (Persistence/Migrations) mỗi lần khởi động — EF tự ghi lại vào bảng
    /// food_emolite."__EFMigrationsHistory" nên migration đã chạy sẽ không chạy lại.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();
    }
}
