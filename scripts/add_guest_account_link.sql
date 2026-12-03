START TRANSACTION;

ALTER TABLE food_emolite.customers ADD device_secret_hash text;

ALTER TABLE food_emolite.customers ADD linked_account_id bigint;

ALTER TABLE food_emolite.customers ADD linked_at timestamp without time zone;

INSERT INTO food_emolite."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261203021718_AddGuestAccountLink', '8.0.0');

COMMIT;

