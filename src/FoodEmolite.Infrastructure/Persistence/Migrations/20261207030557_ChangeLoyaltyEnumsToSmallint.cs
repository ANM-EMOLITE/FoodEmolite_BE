using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodEmolite.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChangeLoyaltyEnumsToSmallint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE food_emolite.loyalty_rewards ALTER COLUMN reward_type TYPE smallint USING CASE reward_type WHEN 'FREE_ITEM' THEN 1 WHEN 'BUY_X_GET_Y' THEN 2 WHEN 'DISCOUNT' THEN 3 END;");

            migrationBuilder.Sql(@"ALTER TABLE food_emolite.loyalty_vouchers ALTER COLUMN reward_type TYPE smallint USING CASE reward_type WHEN 'FREE_ITEM' THEN 1 WHEN 'BUY_X_GET_Y' THEN 2 WHEN 'DISCOUNT' THEN 3 END;");

            migrationBuilder.Sql(@"ALTER TABLE food_emolite.loyalty_vouchers ALTER COLUMN status TYPE smallint USING CASE status WHEN 'AVAILABLE' THEN 1 WHEN 'USED' THEN 2 END;");

            migrationBuilder.Sql(@"ALTER TABLE food_emolite.loyalty_transactions ALTER COLUMN type TYPE smallint USING CASE type WHEN 'ORDER' THEN 1 WHEN 'REVIEW' THEN 2 WHEN 'REDEEM' THEN 3 END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE food_emolite.loyalty_rewards ALTER COLUMN reward_type TYPE character varying(20) USING CASE reward_type WHEN 1 THEN 'FREE_ITEM' WHEN 2 THEN 'BUY_X_GET_Y' WHEN 3 THEN 'DISCOUNT' END;");

            migrationBuilder.Sql(@"ALTER TABLE food_emolite.loyalty_vouchers ALTER COLUMN reward_type TYPE character varying(20) USING CASE reward_type WHEN 1 THEN 'FREE_ITEM' WHEN 2 THEN 'BUY_X_GET_Y' WHEN 3 THEN 'DISCOUNT' END;");

            migrationBuilder.Sql(@"ALTER TABLE food_emolite.loyalty_vouchers ALTER COLUMN status TYPE character varying(20) USING CASE status WHEN 1 THEN 'AVAILABLE' WHEN 2 THEN 'USED' END;");

            migrationBuilder.Sql(@"ALTER TABLE food_emolite.loyalty_transactions ALTER COLUMN type TYPE character varying(20) USING CASE type WHEN 1 THEN 'ORDER' WHEN 2 THEN 'REVIEW' WHEN 3 THEN 'REDEEM' END;");
        }
    }
}
