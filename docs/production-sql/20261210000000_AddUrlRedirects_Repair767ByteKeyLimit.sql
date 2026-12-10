-- Repairs a UrlRedirects table created by the earlier AddUrlRedirects SQL script
-- when creating IX_UrlRedirects_SourcePath failed with MySQL error 1071.
-- Run only if UrlRedirects exists and this migration is NOT in __EFMigrationsHistory.
-- This assumes the table is still empty, as the application has not yet been deployed.

ALTER TABLE `UrlRedirects`
    ADD COLUMN `SourcePathHash` char(64) CHARACTER SET utf8mb4 NULL AFTER `SourcePath`;

UPDATE `UrlRedirects`
SET `SourcePathHash` = LOWER(SHA2(UPPER(`SourcePath`), 256));

ALTER TABLE `UrlRedirects`
    MODIFY COLUMN `SourcePathHash` char(64) CHARACTER SET utf8mb4 NOT NULL;

CREATE UNIQUE INDEX `IX_UrlRedirects_SourcePathHash` ON `UrlRedirects` (`SourcePathHash`);
CREATE INDEX `IX_UrlRedirects_IsEnabled` ON `UrlRedirects` (`IsEnabled`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261210000000_AddUrlRedirects', '8.0.25');
