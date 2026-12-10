START TRANSACTION;

ALTER TABLE food_emolite.order_items ADD note character varying(255);

INSERT INTO food_emolite."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261210044324_AddOrderItemNote', '8.0.0');

COMMIT;
