-- Productize line: ROLLBACK of Combined_Upgrade.sql (18 migrations, newest first).
-- Drops everything the upgrade added (SiteProfiles, AdPlacements, the new columns). Any publisher settings, ad placements
-- and Publisher Settings edits are lost: restore from your backup if you need them. Safe to re-run: a migration is only
-- rolled back while it is still in __EFMigrationsHistory.
SET NAMES utf8mb4;

DROP PROCEDURE IF EXISTS `ProductizeMigrationsScript`;
DELIMITER $$
CREATE PROCEDURE `ProductizeMigrationsScript`()
BEGIN
    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261105000000_AddPolls') THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Stopped: this database does not have 20261105000000_AddPolls in __EFMigrationsHistory. Nothing was changed.';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261220000000_AddNavigationExtraLinks') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `NavigationExtraLinks`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261220000000_AddNavigationExtraLinks';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261213000000_AddArticleAnalyticsDateIndex') THEN
        SET @ix := (SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'ArticleAnalytics' AND index_name = 'IX_ArticleAnalytics_Date_ArticleId_Cover');
        SET @sql := IF(@ix > 0, 'DROP INDEX `IX_ArticleAnalytics_Date_ArticleId_Cover` ON `ArticleAnalytics`', 'DO 0');
        PREPARE stmt FROM @sql;
        EXECUTE stmt;
        DEALLOCATE PREPARE stmt;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261213000000_AddArticleAnalyticsDateIndex';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261212000000_AddPublisherVideos') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `VideoSettingsJson`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261212000000_AddPublisherVideos';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261201130000_ConfigurableEditorialWorkflow') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `EditorialWorkflowMode`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261201130000_ConfigurableEditorialWorkflow';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261201120000_AddAuthorProfileLinks') THEN
        ALTER TABLE `Authors`
            DROP COLUMN `LinkedInUrl`,
            DROP COLUMN `XUrl`,
            DROP COLUMN `InstagramUrl`,
            DROP COLUMN `FacebookUrl`,
            DROP COLUMN `JobTitle`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261201120000_AddAuthorProfileLinks';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261129000000_AddPublisherEmail') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `EmailSettingsJson`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261129000000_AddPublisherEmail';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261116000000_AddPublisherTts') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `TtsSettingsJson`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261116000000_AddPublisherTts';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261115020000_AddPublisherHomeLayout') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `HomeLayoutJson`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261115020000_AddPublisherHomeLayout';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261115010000_AddPublisherCustomBlocks') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `CustomBlocksJson`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261115010000_AddPublisherCustomBlocks';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261115000000_AddPublisherStyleControls') THEN
        DROP TABLE `SiteProfileVersions`;
        ALTER TABLE `SiteProfiles` DROP COLUMN `StyleSettingsJson`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261115000000_AddPublisherStyleControls';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261113000000_AddSiteProfileFontSizes') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `ArticleFontSizePx`;
        ALTER TABLE `SiteProfiles` DROP COLUMN `BaseFontSizePx`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261113000000_AddSiteProfileFontSizes';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261111000000_AddSiteProfileLanguage') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `LanguageCode`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261111000000_AddSiteProfileLanguage';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261026120000_AddPublisherNavigationCategories') THEN
        ALTER TABLE `SiteProfiles`
            DROP COLUMN `NavigationCategoryIds`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261026120000_AddPublisherNavigationCategories';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261023120000_AddSiteProfileFontFamily') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `FontFamily`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261023120000_AddSiteProfileFontFamily';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021151308_ConfigurableLivePlayer') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `LiveThumbnailUrl`;
        ALTER TABLE `SiteProfiles` DROP COLUMN `LiveVideoEmbedUrl`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021151308_ConfigurableLivePlayer';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021150458_CustomPublisherStylesheet') THEN
        ALTER TABLE `SiteProfiles` DROP COLUMN `CustomCss`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021150458_CustomPublisherStylesheet';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021150312_ConfigurableAdTargetSelectors') THEN
        ALTER TABLE `AdPlacements` DROP COLUMN `TargetPosition`;
        ALTER TABLE `AdPlacements` DROP COLUMN `TargetSelector`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021150312_ConfigurableAdTargetSelectors';
    END IF;

    IF EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021145958_ProductizationSettingsAndAdPlacements') THEN
        DROP TABLE `AdPlacements`;
        DROP TABLE `SiteProfiles`;
        DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021145958_ProductizationSettingsAndAdPlacements';
    END IF;

END$$
DELIMITER ;

CALL `ProductizeMigrationsScript`();
DROP PROCEDURE `ProductizeMigrationsScript`;
SELECT `MigrationId` FROM `__EFMigrationsHistory` ORDER BY `MigrationId` DESC LIMIT 20;
