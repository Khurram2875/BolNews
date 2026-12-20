-- Productize line: UPGRADE for the BOL production database (18 migrations).
-- Requires the history through 20261105000000_AddPolls (LiveEvents, SiteSettings, Polls and UrlRedirects already applied).
-- MySQL / MariaDB. Take a verified backup first. Safe to re-run: each migration is skipped when it is already in
-- __EFMigrationsHistory, and the script stops with a message (changing nothing) if the baseline is missing.
-- Run it with a client that understands DELIMITER (mysql / mariadb command line, MySQL Workbench, HeidiSQL, DBeaver).
-- After it, run Production_Seed_BolNews_Pages.sql (BOL only) to load the About / Contact / Privacy... pages.
SET NAMES utf8mb4;

DROP PROCEDURE IF EXISTS `ProductizeMigrationsScript`;
DELIMITER $$
CREATE PROCEDURE `ProductizeMigrationsScript`()
BEGIN
    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261105000000_AddPolls') THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Stopped: this database does not have 20261105000000_AddPolls in __EFMigrationsHistory. Nothing was changed.';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021145958_ProductizationSettingsAndAdPlacements') THEN
        CREATE TABLE `AdPlacements` (
            `Id` int NOT NULL AUTO_INCREMENT,
            `Key` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
            `DisplayName` varchar(160) CHARACTER SET utf8mb4 NOT NULL,
            `ZoneKey` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
            `ElementId` varchar(128) CHARACTER SET utf8mb4 NOT NULL,
            `ProviderUnit` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
            `ContainerClass` varchar(300) CHARACTER SET utf8mb4 NOT NULL,
            `IsEnabled` tinyint(1) NOT NULL,
            `SortOrder` int NOT NULL,
            `ParagraphIndex` int NULL,
            `InsertionMode` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
            `UpdatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
            CONSTRAINT `PK_AdPlacements` PRIMARY KEY (`Id`)
        ) CHARACTER SET=utf8mb4;
        CREATE TABLE `SiteProfiles` (
            `Id` int NOT NULL AUTO_INCREMENT,
            `SiteName` varchar(160) CHARACTER SET utf8mb4 NOT NULL,
            `ShortName` varchar(80) CHARACTER SET utf8mb4 NOT NULL,
            `Tagline` varchar(300) CHARACTER SET utf8mb4 NOT NULL,
            `HeaderLogoUrl` varchar(512) CHARACTER SET utf8mb4 NOT NULL,
            `FooterLogoUrl` varchar(512) CHARACTER SET utf8mb4 NOT NULL,
            `FaviconUrl` varchar(512) CHARACTER SET utf8mb4 NOT NULL,
            `PrimaryColor` varchar(7) CHARACTER SET utf8mb4 NOT NULL,
            `AccentColor` varchar(7) CHARACTER SET utf8mb4 NOT NULL,
            `ThemeName` varchar(40) CHARACTER SET utf8mb4 NOT NULL,
            `LiveStreamUrl` varchar(512) CHARACTER SET utf8mb4 NOT NULL,
            `CopyrightText` varchar(300) CHARACTER SET utf8mb4 NOT NULL,
            `DefaultMetaTitle` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
            `DefaultMetaDescription` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
            `AdScriptUrl` varchar(1024) CHARACTER SET utf8mb4 NULL,
            `WhatsAppUrl` varchar(512) CHARACTER SET utf8mb4 NULL,
            `FacebookUrl` varchar(512) CHARACTER SET utf8mb4 NULL,
            `XUrl` varchar(512) CHARACTER SET utf8mb4 NULL,
            `YouTubeUrl` varchar(512) CHARACTER SET utf8mb4 NULL,
            `InstagramUrl` varchar(512) CHARACTER SET utf8mb4 NULL,
            `TikTokUrl` varchar(512) CHARACTER SET utf8mb4 NULL,
            `UrduEditionUrl` varchar(512) CHARACTER SET utf8mb4 NULL,
            `OtherEditionLabel` varchar(80) CHARACTER SET utf8mb4 NOT NULL,
            `FooterColumnOneLinks` longtext CHARACTER SET utf8mb4 NULL,
            `FooterColumnTwoLinks` longtext CHARACTER SET utf8mb4 NULL,
            `FooterColumnThreeLinks` longtext CHARACTER SET utf8mb4 NULL,
            `AboutContent` longtext CHARACTER SET utf8mb4 NULL,
            `ContactContent` longtext CHARACTER SET utf8mb4 NULL,
            `AdvertiseContent` longtext CHARACTER SET utf8mb4 NULL,
            `BlogsContent` longtext CHARACTER SET utf8mb4 NULL,
            `BrandedContent` longtext CHARACTER SET utf8mb4 NULL,
            `EditorialPolicyContent` longtext CHARACTER SET utf8mb4 NULL,
            `PrivacyPolicyContent` longtext CHARACTER SET utf8mb4 NULL,
            `TermsOfServiceContent` longtext CHARACTER SET utf8mb4 NULL,
            `UpdatedAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
            CONSTRAINT `PK_SiteProfiles` PRIMARY KEY (`Id`)
        ) CHARACTER SET=utf8mb4;
        CREATE UNIQUE INDEX `IX_AdPlacements_Key` ON `AdPlacements` (`Key`);
        CREATE INDEX `IX_AdPlacements_ZoneKey_IsEnabled_SortOrder` ON `AdPlacements` (`ZoneKey`, `IsEnabled`, `SortOrder`);
        INSERT INTO `SiteProfiles` (`Id`, `SiteName`, `ShortName`, `Tagline`, `HeaderLogoUrl`, `FooterLogoUrl`, `FaviconUrl`, `PrimaryColor`, `AccentColor`, `ThemeName`, `LiveStreamUrl`, `CopyrightText`, `DefaultMetaTitle`, `DefaultMetaDescription`, `AdScriptUrl`, `WhatsAppUrl`, `FacebookUrl`, `XUrl`, `YouTubeUrl`, `InstagramUrl`, `TikTokUrl`, `UrduEditionUrl`, `OtherEditionLabel`, `FooterColumnOneLinks`, `FooterColumnTwoLinks`, `FooterColumnThreeLinks`, `UpdatedAt`)
        VALUES (1, 'Bol News', 'BOL News', 'Latest News, Politics, Sports and Entertainment', '/images/logo-black.png', '/images/logo-black.png', '/bol_network.ico', '#d30b12', '#d30b12', 'default', '/live', 'BOL Media Network. All rights reserved.', 'Bol News - Latest News, Politics, Sports and Entertainment', 'Latest news from Bol News', 'https://avads.live/s/av-bolnews.js', 'https://whatsapp.com/channel/0029Vb7ZANWGJP8NYx9M4g0I', 'https://www.facebook.com/BOLNETWORK/', 'https://twitter.com/BOLNETWORK', 'https://www.youtube.com/@BOLNewsofficial', 'https://www.instagram.com/bolnetwork/', 'https://www.tiktok.com/@bolnews', 'https://urdu.bolnews.com', 'Urdu', CONCAT('Latest News|/category/latest-news', CHAR(10), 'Health|/category/health', CHAR(10), 'Showbiz|/category/showbiz', CHAR(10), 'Trending|/category/trending', CHAR(10), 'Viral|/category/viral'), CONCAT('About Us|/about-us', CHAR(10), 'Contact Us|/contact-us', CHAR(10), 'Advertise With Us|/advertise', CHAR(10), 'Urdu|https://urdu.bolnews.com', CHAR(10), 'Live|/live'), CONCAT('Branded Content|/branded-content', CHAR(10), 'Privacy Policy|/privacy-policy', CHAR(10), 'Terms Of Service|/terms-of-service', CHAR(10), 'Editorial Policy|/editorial-policy', CHAR(10), 'Blog|/blogs'), TIMESTAMP '2026-10-21 00:00:00');
        INSERT INTO `AdPlacements` (`Key`, `DisplayName`, `ZoneKey`, `ElementId`, `ProviderUnit`, `ContainerClass`, `IsEnabled`, `SortOrder`, `ParagraphIndex`, `InsertionMode`, `UpdatedAt`)
        VALUES ('site-top-leaderboard', 'Top leaderboard', 'site.top', 'Bolnews_Top_Leaderboard_ATF', 'top-leaderboard-atf', 'bn-ad-slot-leaderboard', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('site-bottom-banner', 'Bottom banner', 'site.bottom', 'Bolnews_Bottom_BTF', 'bottom-btf', 'bn-ad-slot-banner', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('home-sidebar-top', 'Homepage sidebar top', 'home.sidebar.top', 'Bolnews_Sidebar_Top_ATF', 'sidebar-top-atf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('home-sidebar-bottom', 'Homepage sidebar bottom', 'home.sidebar.bottom', 'Bolnews_Sidebar_Bottom_BTF', 'sidebar-bottom-btf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('home-content-incontent', 'Homepage content ad', 'home.content', 'Bolnews_Incontent_Lazy', 'incontent', 'bn-ad-slot-incontent', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('article-sidebar-top', 'Article sidebar top', 'article.sidebar.top', 'Bolnews_Sidebar_Top_ATF', 'sidebar-top-atf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('article-sidebar-bottom', 'Article sidebar bottom', 'article.sidebar.bottom', 'Bolnews_Sidebar_Bottom_BTF', 'sidebar-bottom-btf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('article-inline-incontent', 'Article body ad', 'article.inline', 'Bolnews_Incontent_Lazy', 'incontent', 'bn-ad-slot-incontent', TRUE, 0, 2, 'afterParagraph', TIMESTAMP '2026-10-21 00:00:00'),
        ('category-sidebar-top', 'Category sidebar top', 'category.sidebar.top', 'Bolnews_Sidebar_Top_ATF', 'sidebar-top-atf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('category-sidebar-bottom', 'Category sidebar bottom', 'category.sidebar.bottom', 'Bolnews_Sidebar_Bottom_BTF', 'sidebar-bottom-btf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('category-content-incontent', 'Category content ad', 'category.content', 'Bolnews_Incontent_Lazy', 'incontent', 'bn-ad-slot-incontent', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('tag-sidebar-top', 'Tag sidebar top', 'tag.sidebar.top', 'Bolnews_Sidebar_Top_ATF', 'sidebar-top-atf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('tag-sidebar-bottom', 'Tag sidebar bottom', 'tag.sidebar.bottom', 'Bolnews_Sidebar_Bottom_BTF', 'sidebar-bottom-btf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('tag-content-incontent', 'Tag content ad', 'tag.content', 'Bolnews_Incontent_Lazy', 'incontent', 'bn-ad-slot-incontent', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('search-sidebar-top', 'Search sidebar top', 'search.sidebar.top', 'Bolnews_Sidebar_Top_ATF', 'sidebar-top-atf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('search-sidebar-bottom', 'Search sidebar bottom', 'search.sidebar.bottom', 'Bolnews_Sidebar_Bottom_BTF', 'sidebar-bottom-btf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('search-content-incontent', 'Search results ad', 'search.content', 'Bolnews_Incontent_Lazy', 'incontent', 'bn-ad-slot-incontent', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00'),
        ('video-sidebar-top', 'Video sidebar top', 'video.sidebar.top', 'Bolnews_Sidebar_Top_ATF', 'sidebar-top-atf', 'bn-ad-slot-sidebar', TRUE, 0, NULL, 'zone', TIMESTAMP '2026-10-21 00:00:00');
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261021145958_ProductizationSettingsAndAdPlacements', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021150312_ConfigurableAdTargetSelectors') THEN
        ALTER TABLE `AdPlacements` ADD `TargetPosition` varchar(16) CHARACTER SET utf8mb4 NOT NULL DEFAULT '';
        ALTER TABLE `AdPlacements` ADD `TargetSelector` varchar(500) CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261021150312_ConfigurableAdTargetSelectors', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021150458_CustomPublisherStylesheet') THEN
        ALTER TABLE `SiteProfiles` ADD `CustomCss` longtext CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261021150458_CustomPublisherStylesheet', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261021151308_ConfigurableLivePlayer') THEN
        ALTER TABLE `SiteProfiles` ADD `LiveThumbnailUrl` varchar(512) CHARACTER SET utf8mb4 NULL;
        ALTER TABLE `SiteProfiles` ADD `LiveVideoEmbedUrl` varchar(1024) CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261021151308_ConfigurableLivePlayer', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261023120000_AddSiteProfileFontFamily') THEN
        ALTER TABLE `SiteProfiles`
            ADD COLUMN `FontFamily` varchar(80) CHARACTER SET utf8mb4 NOT NULL DEFAULT 'Inter';
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261023120000_AddSiteProfileFontFamily', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261026120000_AddPublisherNavigationCategories') THEN
        ALTER TABLE `SiteProfiles`
            ADD COLUMN `NavigationCategoryIds` varchar(100) CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261026120000_AddPublisherNavigationCategories', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261111000000_AddSiteProfileLanguage') THEN
        ALTER TABLE `SiteProfiles`
            ADD COLUMN `LanguageCode` varchar(8) CHARACTER SET utf8mb4 NOT NULL DEFAULT 'en';
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261111000000_AddSiteProfileLanguage', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261113000000_AddSiteProfileFontSizes') THEN
        ALTER TABLE `SiteProfiles` ADD COLUMN `BaseFontSizePx` int NOT NULL DEFAULT 16;
        ALTER TABLE `SiteProfiles` ADD COLUMN `ArticleFontSizePx` int NOT NULL DEFAULT 0;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261113000000_AddSiteProfileFontSizes', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261115000000_AddPublisherStyleControls') THEN
        ALTER TABLE `SiteProfiles` ADD COLUMN `StyleSettingsJson` longtext CHARACTER SET utf8mb4 NULL;
        CREATE TABLE `SiteProfileVersions` (
            `Id` int NOT NULL AUTO_INCREMENT,
            `CreatedAt` datetime(6) NOT NULL,
            `CreatedBy` varchar(256) CHARACTER SET utf8mb4 NULL,
            `Note` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
            `SnapshotJson` longtext CHARACTER SET utf8mb4 NOT NULL,
            CONSTRAINT `PK_SiteProfileVersions` PRIMARY KEY (`Id`)
        ) CHARACTER SET=utf8mb4;
        CREATE INDEX `IX_SiteProfileVersions_CreatedAt` ON `SiteProfileVersions` (`CreatedAt`);
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261115000000_AddPublisherStyleControls', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261115010000_AddPublisherCustomBlocks') THEN
        ALTER TABLE `SiteProfiles` ADD COLUMN `CustomBlocksJson` longtext CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261115010000_AddPublisherCustomBlocks', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261115020000_AddPublisherHomeLayout') THEN
        ALTER TABLE `SiteProfiles` ADD COLUMN `HomeLayoutJson` longtext CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261115020000_AddPublisherHomeLayout', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261116000000_AddPublisherTts') THEN
        ALTER TABLE `SiteProfiles` ADD COLUMN `TtsSettingsJson` longtext CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261116000000_AddPublisherTts', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261129000000_AddPublisherEmail') THEN
        ALTER TABLE `SiteProfiles` ADD COLUMN `EmailSettingsJson` longtext CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261129000000_AddPublisherEmail', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261201120000_AddAuthorProfileLinks') THEN
        ALTER TABLE `Authors`
            ADD COLUMN `JobTitle` varchar(120) CHARACTER SET utf8mb4 NULL,
            ADD COLUMN `FacebookUrl` varchar(500) CHARACTER SET utf8mb4 NULL,
            ADD COLUMN `InstagramUrl` varchar(500) CHARACTER SET utf8mb4 NULL,
            ADD COLUMN `XUrl` varchar(500) CHARACTER SET utf8mb4 NULL,
            ADD COLUMN `LinkedInUrl` varchar(500) CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261201120000_AddAuthorProfileLinks', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261201130000_ConfigurableEditorialWorkflow') THEN
        ALTER TABLE `SiteProfiles`
            ADD COLUMN `EditorialWorkflowMode` int NOT NULL DEFAULT 1;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261201130000_ConfigurableEditorialWorkflow', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261212000000_AddPublisherVideos') THEN
        ALTER TABLE `SiteProfiles` ADD COLUMN `VideoSettingsJson` longtext CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261212000000_AddPublisherVideos', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261213000000_AddArticleAnalyticsDateIndex') THEN
        SET @ix := (SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'ArticleAnalytics' AND index_name = 'IX_ArticleAnalytics_Date_ArticleId_Cover');
        SET @sql := IF(@ix = 0, 'CREATE INDEX `IX_ArticleAnalytics_Date_ArticleId_Cover` ON `ArticleAnalytics` (`Date`, `ArticleId`, `Impressions`, `Clicks`)', 'DO 0');
        PREPARE stmt FROM @sql;
        EXECUTE stmt;
        DEALLOCATE PREPARE stmt;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261213000000_AddArticleAnalyticsDateIndex', '8.0.25');
    END IF;

    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261220000000_AddNavigationExtraLinks') THEN
        ALTER TABLE `SiteProfiles` ADD COLUMN `NavigationExtraLinks` longtext CHARACTER SET utf8mb4 NULL;
        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('20261220000000_AddNavigationExtraLinks', '8.0.25');
    END IF;

END$$
DELIMITER ;

CALL `ProductizeMigrationsScript`();
DROP PROCEDURE `ProductizeMigrationsScript`;
SELECT `MigrationId` FROM `__EFMigrationsHistory` ORDER BY `MigrationId` DESC LIMIT 20;
