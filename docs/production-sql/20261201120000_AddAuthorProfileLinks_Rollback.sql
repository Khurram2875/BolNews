-- Removes author profile social links and professional title.
-- MySQL / MariaDB. Back up the production database first.
-- This permanently deletes values saved in these five author profile columns.
-- Run only when rolling the application back to a version before this migration.

START TRANSACTION;

ALTER TABLE `Authors`
    DROP COLUMN `LinkedInUrl`,
    DROP COLUMN `XUrl`,
    DROP COLUMN `InstagramUrl`,
    DROP COLUMN `FacebookUrl`,
    DROP COLUMN `JobTitle`;

DELETE FROM `__EFMigrationsHistory`
WHERE `MigrationId` = '20261201120000_AddAuthorProfileLinks';

COMMIT;
