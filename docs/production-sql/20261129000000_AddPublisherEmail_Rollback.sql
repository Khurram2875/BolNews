START TRANSACTION;

ALTER TABLE `SiteProfiles` DROP COLUMN `EmailSettingsJson`;

DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261129000000_AddPublisherEmail';

COMMIT;
