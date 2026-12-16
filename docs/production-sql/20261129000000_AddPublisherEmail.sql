-- Publisher outgoing email (SMTP) settings. Run after 20261116000000_AddPublisherTts.
START TRANSACTION;

ALTER TABLE `SiteProfiles` ADD COLUMN `EmailSettingsJson` longtext CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261129000000_AddPublisherEmail', '8.0.25');

COMMIT;
