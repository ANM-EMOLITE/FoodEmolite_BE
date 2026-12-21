using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FoodEmolite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreStaffAndRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "store_roles",
                schema: "food_emolite",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_ref_code = table.Column<string>(type: "text", nullable: false),
                    fixed_code = table.Column<string>(type: "text", nullable: true),
                    role_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    permissions = table.Column<List<string>>(type: "text[]", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    ref_code = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_store_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "store_staffs",
                schema: "food_emolite",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    store_ref_code = table.Column<string>(type: "text", nullable: false),
                    account_id = table.Column<long>(type: "bigint", nullable: false),
                    role_id = table.Column<long>(type: "bigint", nullable: false),
                    staff_code = table.Column<string>(type: "text", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    ref_code = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_store_staffs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_store_roles_store_ref_code_fixed_code",
                schema: "food_emolite",
                table: "store_roles",
                columns: new[] { "store_ref_code", "fixed_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_store_staffs_account_id",
                schema: "food_emolite",
                table: "store_staffs",
                column: "account_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_store_staffs_role_id",
                schema: "food_emolite",
                table: "store_staffs",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_store_staffs_store_ref_code_staff_code",
                schema: "food_emolite",
                table: "store_staffs",
                columns: new[] { "store_ref_code", "staff_code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "store_roles",
                schema: "food_emolite");

            migrationBuilder.DropTable(
                name: "store_staffs",
                schema: "food_emolite");
        }
    }
}
