using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FoodEmolite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMonthlyRevenueReport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "monthly_revenue_reports",
                schema: "food_emolite",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_ref_code = table.Column<string>(type: "text", nullable: false),
                    report_month = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    sent_to_email = table.Column<string>(type: "text", nullable: true),
                    ref_code = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_monthly_revenue_reports", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_monthly_revenue_reports_store_ref_code_report_month",
                schema: "food_emolite",
                table: "monthly_revenue_reports",
                columns: new[] { "store_ref_code", "report_month" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "monthly_revenue_reports",
                schema: "food_emolite");
        }
    }
}
