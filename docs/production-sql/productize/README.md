# Production database upgrades

## BOL production (current): 3 steps

Applies to the production database whose `__EFMigrationsHistory` already contains everything through `20261105000000_AddPolls` and `20261210000000_AddUrlRedirects`.

1. Take a verified backup.
2. Run `Combined_Upgrade.sql` (18 migrations: publisher settings, ad placements, style, blocks, home layout, TTS, email, author links, editorial workflow, videos, analytics index, extra menu links). Each migration is skipped when already applied, so it is safe to re-run, and it stops without changing anything if the baseline is missing. Use a client that understands `DELIMITER` (`mysql`/`mariadb` CLI, MySQL Workbench, HeidiSQL, DBeaver).
3. Run `Production_Seed_BolNews_Pages.sql` (BOL only). It loads the About, Contact, Advertise, Blogs, Branded Content, Editorial Policy, Privacy and Terms pages (same wording and search titles as the old hard-coded pages) into Publisher Settings. It only fills pages that are still empty.

Then deploy the new build. Rollback: `Combined_Rollback.sql` (and `Production_Seed_BolNews_Pages_Rollback.sql` for the pages). Regenerate the two combined files with `python3 tools/build-production-sql.py` after adding a migration.

The `*_FromInternalLinkRules.sql` bundles are the older, longer versions for a database that stops at `20261018132435_AddArticleInternalLinkRules`; do not use them on BOL production (they would try to create tables it already has).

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
