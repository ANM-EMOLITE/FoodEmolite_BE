using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodEmolite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGuestAccountLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "device_secret_hash",
                schema: "food_emolite",
                table: "customers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "linked_account_id",
                schema: "food_emolite",
                table: "customers",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "linked_at",
                schema: "food_emolite",
                table: "customers",
                type: "timestamp without time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "device_secret_hash",
                schema: "food_emolite",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "linked_account_id",
                schema: "food_emolite",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "linked_at",
                schema: "food_emolite",
                table: "customers");
        }
    }
}
