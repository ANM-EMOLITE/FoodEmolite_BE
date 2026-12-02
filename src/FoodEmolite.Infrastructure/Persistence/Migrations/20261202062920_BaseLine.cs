using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodEmolite.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Mốc ban đầu: DB đã có đủ bảng (tạo bằng scripts/*.sql + DatabaseSchemaUpdater cũ) nên không tạo gì,
    /// chỉ ghi vào __EFMigrationsHistory để các migration sau so sánh từ đây.
    /// </summary>
    public partial class BaseLine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
