START TRANSACTION;

ALTER TABLE food_emolite.loyalty_rewards ALTER COLUMN reward_type TYPE smallint USING CASE reward_type WHEN 'FREE_ITEM' THEN 1 WHEN 'BUY_X_GET_Y' THEN 2 WHEN 'DISCOUNT' THEN 3 END;

ALTER TABLE food_emolite.loyalty_vouchers ALTER COLUMN reward_type TYPE smallint USING CASE reward_type WHEN 'FREE_ITEM' THEN 1 WHEN 'BUY_X_GET_Y' THEN 2 WHEN 'DISCOUNT' THEN 3 END;

ALTER TABLE food_emolite.loyalty_vouchers ALTER COLUMN status TYPE smallint USING CASE status WHEN 'AVAILABLE' THEN 1 WHEN 'USED' THEN 2 END;

ALTER TABLE food_emolite.loyalty_transactions ALTER COLUMN type TYPE smallint USING CASE type WHEN 'ORDER' THEN 1 WHEN 'REVIEW' THEN 2 WHEN 'REDEEM' THEN 3 END;

INSERT INTO food_emolite."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261207030557_ChangeLoyaltyEnumsToSmallint', '8.0.0');

COMMIT;

