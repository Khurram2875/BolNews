# Production database upgrades

## Installer-managed Linux deployments

Use the upgrade procedure in [installation.md](../../productization/installation.md). The guided installer connects with the separate database migrator account and applies pending EF Core migrations. Do not also run the SQL upgrade bundle for the same release.

## Manual SQL upgrade

The combined SQL bundle targets a database whose `__EFMigrationsHistory` includes `20261018132435_AddArticleInternalLinkRules`. Confirm the target database and migration history before proceeding, and take a verified database backup. The bundle applies the productization and publisher customization migrations through `20261212000000_AddPublisherVideos`:

1. `20261021145958_ProductizationSettingsAndAdPlacements` (plus the related ad selector, stylesheet, and live-player columns included in `BolNews.Persistence/Sql/20261021_Productization_Upgrade.sql`)
2. `20261023120000_AddSiteProfileFontFamily`
3. `20261026120000_AddPublisherNavigationCategories`
4. `20261029000000_AddLiveEvents`
5. `20261030000000_AddLiveEventElectionCards`
6. `20261103000000_AddLiveEventIntro`
7. `20261104000000_AddSiteSettings`
8. `20261105000000_AddPolls`
9. `20261111000000_AddSiteProfileLanguage`
10. `20261113000000_AddSiteProfileFontSizes`
11. `20261115000000_AddPublisherStyleControls`
12. `20261115010000_AddPublisherCustomBlocks`
13. `20261115020000_AddPublisherHomeLayout`
14. `20261116000000_AddPublisherTts`
15. `20261129000000_AddPublisherEmail`
16. `20261201120000_AddAuthorProfileLinks`
17. `20261201130000_ConfigurableEditorialWorkflow`
18. `20261212000000_AddPublisherVideos`

Apply `Combined_Upgrade.sql` once, or apply the matching individual upgrade scripts in order. If some migrations are already applied, compare `__EFMigrationsHistory` with the bundle and apply only the missing steps; do not rerun DDL blindly. `Combined_Rollback.sql` removes the corresponding tables and columns and can discard publisher-edited settings. Prefer restoring the pre-upgrade backup to recover data.

Production databases that already ran `20261210000000_AddUrlRedirects` (the URL Redirects feature) need nothing extra: the bundle never touches that table, and its migrations are independent of it. Do not run `Combined_Upgrade.sql` twice, and apply it before deploying the new build.

For local development, EF Core `Update-Database` applies migrations represented by the checked-out branch. The production SQL bundle must match the branch and migration baseline of the target database.
