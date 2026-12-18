-- Covering index so the admin Dashboard date-range analytics queries do not scan the whole ArticleAnalytics table.
-- Safe to re-run: the index is created only if it does not exist yet. Run after 20261212000000_AddPublisherVideos.
START TRANSACTION;

SET @ix := (SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'ArticleAnalytics' AND index_name = 'IX_ArticleAnalytics_Date_ArticleId_Cover');
SET @sql := IF(@ix = 0, 'CREATE INDEX `IX_ArticleAnalytics_Date_ArticleId_Cover` ON `ArticleAnalytics` (`Date`, `ArticleId`, `Impressions`, `Clicks`)', 'DO 0');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261213000000_AddArticleAnalyticsDateIndex', '8.0.25');

COMMIT;
