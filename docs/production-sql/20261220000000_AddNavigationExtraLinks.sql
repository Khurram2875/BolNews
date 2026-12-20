-- Extra main-menu links (Label|url per line) for the publisher navigation. Run after 20261213000000_AddArticleAnalyticsDateIndex.
START TRANSACTION;

ALTER TABLE `SiteProfiles` ADD COLUMN `NavigationExtraLinks` longtext CHARACTER SET utf8mb4 NULL;

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261220000000_AddNavigationExtraLinks', '8.0.25');

COMMIT;
