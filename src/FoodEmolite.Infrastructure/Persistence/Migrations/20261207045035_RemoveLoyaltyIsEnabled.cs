using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodEmolite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLoyaltyIsEnabled : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_enabled",
                schema: "food_emolite",
                table: "loyalty_settings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_enabled",
                schema: "food_emolite",
                table: "loyalty_settings",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
