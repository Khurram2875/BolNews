-- Adds publisher-selected editorial workflow mode. Existing publishers retain Author + Sub-editor direct publishing (mode 1).
START TRANSACTION;

ALTER TABLE `SiteProfiles`
    ADD COLUMN `EditorialWorkflowMode` int NOT NULL DEFAULT 1;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261201130000_ConfigurableEditorialWorkflow', '8.0.25');

COMMIT;
