-- EF Core migration: 20261210000000_AddUrlRedirects
-- Adds the UrlRedirects table for admin-managed Bolnews.com URL redirects.
-- Back up the database first. Run once against the intended production database.
-- Confirm the database has not already applied this migration before running.
-- The fixed-size SourcePathHash index stays within older MySQL 767-byte key limits.
-- If the table already exists from the earlier failed script, use the repair script instead.

CREATE TABLE `UrlRedirects` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `SourcePath` varchar(700) CHARACTER SET utf8mb4 NOT NULL,
    `SourcePathHash` char(64) CHARACTER SET utf8mb4 NOT NULL,
    `DestinationUrl` varchar(2048) CHARACTER SET utf8mb4 NOT NULL,
    `IsPermanent` tinyint(1) NOT NULL,
    `IsEnabled` tinyint(1) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `CreatedBy` varchar(450) CHARACTER SET utf8mb4 NULL,
    `UpdatedAt` datetime(6) NULL,
    `UpdatedBy` varchar(450) CHARACTER SET utf8mb4 NULL,
    `IsDeleted` tinyint(1) NOT NULL,
    CONSTRAINT `PK_UrlRedirects` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE UNIQUE INDEX `IX_UrlRedirects_SourcePathHash` ON `UrlRedirects` (`SourcePathHash`);
CREATE INDEX `IX_UrlRedirects_IsEnabled` ON `UrlRedirects` (`IsEnabled`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261210000000_AddUrlRedirects', '8.0.25');
