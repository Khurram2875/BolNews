START TRANSACTION;

ALTER TABLE `SiteProfiles` DROP COLUMN `VideoSettingsJson`;

DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261212000000_AddPublisherVideos';

COMMIT;
