-- Rollback for EF Core migration: 20261210000000_AddUrlRedirects
-- Removes the UrlRedirects table, including the SourcePathHash index, and migration record.
-- WARNING: permanently deletes all configured URL redirects. Back up first.
-- Restore an application version without the URL Redirects feature before running.

DROP TABLE IF EXISTS `UrlRedirects`;

DELETE FROM `__EFMigrationsHistory`
WHERE `MigrationId` = '20261210000000_AddUrlRedirects';
