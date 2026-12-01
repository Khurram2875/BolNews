-- Removes publisher-selected editorial workflow mode.
START TRANSACTION;

ALTER TABLE `SiteProfiles` DROP COLUMN `EditorialWorkflowMode`;

DELETE FROM `__EFMigrationsHistory`
WHERE `MigrationId` = '20261201130000_ConfigurableEditorialWorkflow';

COMMIT;
