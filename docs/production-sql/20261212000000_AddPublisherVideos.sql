-- Publisher video carousel settings. Run after 20261201130000_ConfigurableEditorialWorkflow.
START TRANSACTION;

ALTER TABLE `SiteProfiles` ADD COLUMN `VideoSettingsJson` longtext CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261212000000_AddPublisherVideos', '8.0.25');

COMMIT;
