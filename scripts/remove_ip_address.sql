START TRANSACTION;

ALTER TABLE food_emolite.user_sessions DROP COLUMN ip_address;

ALTER TABLE food_emolite.orders DROP COLUMN ip_address;

INSERT INTO food_emolite."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261203022631_RemoveIpAddress', '8.0.0');

COMMIT;

