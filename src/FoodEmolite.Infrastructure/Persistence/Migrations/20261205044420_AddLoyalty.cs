using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FoodEmolite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoyalty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "loyalty_discount",
                schema: "food_emolite",
                table: "orders",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<long>(
                name: "loyalty_voucher_id",
                schema: "food_emolite",
                table: "orders",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "loyalty_rewards",
                schema: "food_emolite",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_ref_code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    reward_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    points_cost = table.Column<int>(type: "integer", nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    max_item_price = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    buy_quantity = table.Column<int>(type: "integer", nullable: true),
                    get_quantity = table.Column<int>(type: "integer", nullable: true),
                    store_food_ids = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    ref_code = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loyalty_rewards", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "loyalty_settings",
                schema: "food_emolite",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_ref_code = table.Column<string>(type: "text", nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    order_points = table.Column<int>(type: "integer", nullable: false),
                    review_points = table.Column<int>(type: "integer", nullable: false),
                    review_image_points = table.Column<int>(type: "integer", nullable: false),
                    ref_code = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loyalty_settings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "loyalty_transactions",
                schema: "food_emolite",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_ref_code = table.Column<string>(type: "text", nullable: false),
                    customer_account_id = table.Column<long>(type: "bigint", nullable: true),
                    customer_id = table.Column<long>(type: "bigint", nullable: true),
                    points = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: true),
                    voucher_id = table.Column<long>(type: "bigint", nullable: true),
                    note = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    ref_code = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loyalty_transactions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "loyalty_vouchers",
                schema: "food_emolite",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_ref_code = table.Column<string>(type: "text", nullable: false),
                    reward_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_account_id = table.Column<long>(type: "bigint", nullable: true),
                    customer_id = table.Column<long>(type: "bigint", nullable: true),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    reward_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    points_cost = table.Column<int>(type: "integer", nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    max_item_price = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    buy_quantity = table.Column<int>(type: "integer", nullable: true),
                    get_quantity = table.Column<int>(type: "integer", nullable: true),
                    store_food_ids = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    used_order_id = table.Column<long>(type: "bigint", nullable: true),
                    used_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ref_code = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loyalty_vouchers", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_rewards_store_ref_code",
                schema: "food_emolite",
                table: "loyalty_rewards",
                column: "store_ref_code");

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_settings_store_ref_code",
                schema: "food_emolite",
                table: "loyalty_settings",
                column: "store_ref_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_order_id",
                schema: "food_emolite",
                table: "loyalty_transactions",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_store_ref_code_customer_account_id",
                schema: "food_emolite",
                table: "loyalty_transactions",
                columns: new[] { "store_ref_code", "customer_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_store_ref_code_customer_id",
                schema: "food_emolite",
                table: "loyalty_transactions",
                columns: new[] { "store_ref_code", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_vouchers_store_ref_code_customer_account_id",
                schema: "food_emolite",
                table: "loyalty_vouchers",
                columns: new[] { "store_ref_code", "customer_account_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_vouchers_store_ref_code_customer_id",
                schema: "food_emolite",
                table: "loyalty_vouchers",
                columns: new[] { "store_ref_code", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_vouchers_used_order_id",
                schema: "food_emolite",
                table: "loyalty_vouchers",
                column: "used_order_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loyalty_rewards",
                schema: "food_emolite");

            migrationBuilder.DropTable(
                name: "loyalty_settings",
                schema: "food_emolite");

            migrationBuilder.DropTable(
                name: "loyalty_transactions",
                schema: "food_emolite");

            migrationBuilder.DropTable(
                name: "loyalty_vouchers",
                schema: "food_emolite");

            migrationBuilder.DropColumn(
                name: "loyalty_discount",
                schema: "food_emolite",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "loyalty_voucher_id",
                schema: "food_emolite",
                table: "orders");
        }
    }
}
