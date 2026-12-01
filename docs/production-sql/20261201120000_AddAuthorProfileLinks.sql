-- Author professional title and optional social profile links.
-- MySQL / MariaDB. Back up the production database first.
-- Run once, after 20261129000000_AddPublisherEmail, and before deploying the app build that uses this migration.
-- The __EFMigrationsHistory entry prevents EF from trying to apply the same migration again.

START TRANSACTION;

ALTER TABLE `Authors`
    ADD COLUMN `JobTitle` varchar(120) CHARACTER SET utf8mb4 NULL,
    ADD COLUMN `FacebookUrl` varchar(500) CHARACTER SET utf8mb4 NULL,
    ADD COLUMN `InstagramUrl` varchar(500) CHARACTER SET utf8mb4 NULL,
    ADD COLUMN `XUrl` varchar(500) CHARACTER SET utf8mb4 NULL,
    ADD COLUMN `LinkedInUrl` varchar(500) CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261201120000_AddAuthorProfileLinks', '8.0.25');

COMMIT;
