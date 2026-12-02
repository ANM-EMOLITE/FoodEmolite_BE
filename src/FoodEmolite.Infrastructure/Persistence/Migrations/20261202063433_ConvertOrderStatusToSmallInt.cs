using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodEmolite.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Gộp order_status + payment_status (chữ) thành 1 cột status smallint:
    /// 1 Chưa thanh toán, 2 Đã thanh toán, 3 Đã huỷ, 4 Đã hoàn (huỷ sau khi đã thanh toán).
    /// order_histories.old_status / new_status cũng chuyển sang smallint theo cùng mã.
    /// </summary>
    public partial class ConvertOrderStatusToSmallInt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE food_emolite.orders ADD COLUMN status smallint;

                UPDATE food_emolite.orders o
                SET status = CASE
                    WHEN o.order_status = 'CANCELLED' AND EXISTS (
                        SELECT 1 FROM food_emolite.order_histories h
                        WHERE h.order_id = o.id AND h.changed_note = 'Huỷ đơn đã thanh toán') THEN 4
                    WHEN o.order_status = 'CANCELLED' THEN 3
                    WHEN o.payment_status = 'PAID' THEN 2
                    ELSE 1
                END;

                ALTER TABLE food_emolite.orders ALTER COLUMN status SET NOT NULL;
                ALTER TABLE food_emolite.orders DROP COLUMN order_status;
                ALTER TABLE food_emolite.orders DROP COLUMN payment_status;

                ALTER TABLE food_emolite.order_histories ADD COLUMN old_status_code smallint;
                ALTER TABLE food_emolite.order_histories ADD COLUMN new_status_code smallint;

                UPDATE food_emolite.order_histories
                SET old_status_code = CASE old_status
                        WHEN 'UNPAID' THEN 1 WHEN 'PENDING' THEN 1 WHEN 'CONFIRMED' THEN 1
                        WHEN 'PAID' THEN 2 WHEN 'COMPLETED' THEN 2
                        WHEN 'CANCELLED' THEN 3
                    END,
                    new_status_code = CASE new_status
                        WHEN 'UNPAID' THEN 1 WHEN 'PENDING' THEN 1 WHEN 'CONFIRMED' THEN 1
                        WHEN 'PAID' THEN 2 WHEN 'COMPLETED' THEN 2
                        WHEN 'CANCELLED' THEN 3
                        ELSE 1
                    END;

                -- Đơn đã hoàn: dòng "Huỷ đơn đã thanh toán" (PAID → UNPAID) và dòng huỷ đi kèm đều thành Đã thanh toán → Đã hoàn.
                UPDATE food_emolite.order_histories h
                SET old_status_code = 2, new_status_code = 4
                FROM food_emolite.orders o
                WHERE o.id = h.order_id
                  AND o.status = 4
                  AND (h.changed_note = 'Huỷ đơn đã thanh toán' OR h.new_status = 'CANCELLED');

                ALTER TABLE food_emolite.order_histories DROP COLUMN old_status;
                ALTER TABLE food_emolite.order_histories DROP COLUMN new_status;
                ALTER TABLE food_emolite.order_histories RENAME COLUMN old_status_code TO old_status;
                ALTER TABLE food_emolite.order_histories RENAME COLUMN new_status_code TO new_status;
                ALTER TABLE food_emolite.order_histories ALTER COLUMN new_status SET NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE food_emolite.orders ADD COLUMN order_status text;
                ALTER TABLE food_emolite.orders ADD COLUMN payment_status text;

                UPDATE food_emolite.orders
                SET order_status = CASE WHEN status IN (3, 4) THEN 'CANCELLED' ELSE 'PENDING' END,
                    payment_status = CASE WHEN status = 2 THEN 'PAID' ELSE 'UNPAID' END;

                ALTER TABLE food_emolite.orders ALTER COLUMN order_status SET NOT NULL;
                ALTER TABLE food_emolite.orders ALTER COLUMN payment_status SET NOT NULL;
                ALTER TABLE food_emolite.orders DROP COLUMN status;

                ALTER TABLE food_emolite.order_histories
                    ALTER COLUMN old_status TYPE text USING (CASE old_status WHEN 1 THEN 'UNPAID' WHEN 2 THEN 'PAID' WHEN 3 THEN 'CANCELLED' WHEN 4 THEN 'CANCELLED' END);
                ALTER TABLE food_emolite.order_histories
                    ALTER COLUMN new_status TYPE text USING (CASE new_status WHEN 1 THEN 'UNPAID' WHEN 2 THEN 'PAID' WHEN 3 THEN 'CANCELLED' WHEN 4 THEN 'CANCELLED' END);
                """);
        }
    }
}
