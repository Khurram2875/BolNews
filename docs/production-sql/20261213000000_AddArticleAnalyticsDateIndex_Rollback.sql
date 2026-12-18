START TRANSACTION;

SET @ix := (SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'ArticleAnalytics' AND index_name = 'IX_ArticleAnalytics_Date_ArticleId_Cover');
SET @sql := IF(@ix > 0, 'DROP INDEX `IX_ArticleAnalytics_Date_ArticleId_Cover` ON `ArticleAnalytics`', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261213000000_AddArticleAnalyticsDateIndex';

COMMIT;
