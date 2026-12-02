START TRANSACTION;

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

INSERT INTO food_emolite."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261202063433_ConvertOrderStatusToSmallInt', '8.0.0');

COMMIT;

