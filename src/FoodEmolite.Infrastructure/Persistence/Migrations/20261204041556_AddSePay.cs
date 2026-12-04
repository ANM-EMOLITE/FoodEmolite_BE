using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FoodEmolite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSePay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sepay_links",
                schema: "food_emolite",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_ref_code = table.Column<string>(type: "text", nullable: false),
                    api_key = table.Column<string>(type: "text", nullable: false),
                    api_token = table.Column<string>(type: "text", nullable: true),
                    last_received_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ref_code = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sepay_links", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sepay_transactions",
                schema: "food_emolite",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_ref_code = table.Column<string>(type: "text", nullable: false),
                    transaction_id = table.Column<string>(type: "text", nullable: false),
                    gateway = table.Column<string>(type: "text", nullable: true),
                    account_number = table.Column<string>(type: "text", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    content = table.Column<string>(type: "text", nullable: true),
                    reference_code = table.Column<string>(type: "text", nullable: true),
                    transaction_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    raw_data = table.Column<string>(type: "text", nullable: true),
                    order_id = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<short>(type: "smallint", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    ref_code = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sepay_transactions", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sepay_links_api_key",
                schema: "food_emolite",
                table: "sepay_links",
                column: "api_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sepay_links_store_ref_code",
                schema: "food_emolite",
                table: "sepay_links",
                column: "store_ref_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sepay_transactions_store_ref_code_status",
                schema: "food_emolite",
                table: "sepay_transactions",
                columns: new[] { "store_ref_code", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_sepay_transactions_store_ref_code_transaction_id",
                schema: "food_emolite",
                table: "sepay_transactions",
                columns: new[] { "store_ref_code", "transaction_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sepay_links",
                schema: "food_emolite");

            migrationBuilder.DropTable(
                name: "sepay_transactions",
                schema: "food_emolite");
        }
    }
}
