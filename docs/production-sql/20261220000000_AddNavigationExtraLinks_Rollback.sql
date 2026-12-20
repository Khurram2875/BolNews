START TRANSACTION;

ALTER TABLE `SiteProfiles` DROP COLUMN `NavigationExtraLinks`;

DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261220000000_AddNavigationExtraLinks';

COMMIT;
