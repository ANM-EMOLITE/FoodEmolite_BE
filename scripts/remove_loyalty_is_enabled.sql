START TRANSACTION;

ALTER TABLE food_emolite.loyalty_settings DROP COLUMN is_enabled;

INSERT INTO food_emolite."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261207045035_RemoveLoyaltyIsEnabled', '8.0.0');

COMMIT;

