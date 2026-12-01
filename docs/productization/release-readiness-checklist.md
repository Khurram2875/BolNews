# CMS release-readiness checklist

Use one copy of this checklist for each release candidate and test environment. Mark each row `☑ Pass`, `☒ Fail`, or `N/A`, and record brief evidence or follow-up notes. Do not record passwords, API keys, or database credentials here.

## Test record

| Field | Value |
|---|---|
| Release/version or commit | |
| Tester | |
| Test date and timezone | |
| Environment/hostname | |
| OS and version | |
| Install type | ☐ Fresh install ☐ Upgrade rehearsal |
| Database type/version | |
| Result | ☐ Ready ☐ Ready with follow-ups ☐ Not ready |

## 1. Release bundle and prerequisites

| Status | Check | Evidence / remarks |
|---|---|---|
| ☐ | Record the release commit/version and confirm the bundle is for `linux-x64`. | |
| ☐ | Confirm the bundle contains `website/`, `installer/cms-installer`, `INSTALL.txt`, the productization guides, and the production SQL upgrade/rollback files. | |
| ☐ | Confirm the build/publish completed successfully. Review and record any build warnings that need a decision before launch. | |
| ☐ | Use a clean Debian or Ubuntu test server/VM with an administrator account and internet or an approved apt mirror. | |
| ☐ | Confirm the intended public hostname resolves to the test server and required inbound ports are allowed. | |
| ☐ | Confirm the test host has no unrelated application or database that could be affected by the installer. | |
| ☐ | Keep a copy of the release bundle and record its checksum or other release identifier. | |

## 2. Fresh installation rehearsal

Follow [Fresh installation](installation.md). Use a test hostname, test database, and test administrator account.

| Status | Check | Evidence / remarks |
|---|---|---|
| ☐ | Extract the release bundle and read `INSTALL.txt` and the installation guide before running the installer. | |
| ☐ | Run the installer with `--dry-run`; review the planned site name, paths, ports, database, and service before proceeding. | |
| ☐ | Run the installer for real and record the answers that are safe to retain (never record passwords). | |
| ☐ | If MariaDB/MySQL is installed by the installer, confirm it starts and the new database is created. | |
| ☐ | Confirm the installer creates separate application and migration database users limited to the intended database. | |
| ☐ | Confirm migrations and seed data complete, including the initial CMS administrator and site profile. | |
| ☐ | Confirm the Apache configuration passes its configuration check, is enabled, and routes the hostname to the CMS service. | |
| ☐ | Confirm the systemd service starts, survives a restart, and the installer reports the site responding. | |
| ☐ | Confirm the runtime settings file is root-only and contains no unplanned secrets or placeholder credentials. | |
| ☐ | Confirm the Data Protection key directory exists, is writable by the service account, and persists across service restart. | |
| ☐ | Confirm uploaded media survives an application/service restart. | |
| ☐ | Confirm installer logs are available and do not contain the entered passwords or API keys. | |

## 3. Site and account smoke checks

| Status | Check | Evidence / remarks |
|---|---|---|
| ☐ | Open the public site over the configured URL and confirm HTTPS behavior matches the setup. | |
| ☐ | Open `/health`; confirm the health endpoint responds successfully. | |
| ☐ | Sign in with the initial administrator, sign out, and sign back in. Confirm the account is not using a shared/default password. | |
| ☐ | Confirm the publisher’s site name appears in the browser title, login/admin branding, and outgoing site text where configured. | |
| ☐ | Confirm a non-admin account cannot open admin-only pages or perform admin actions. | |
| ☐ | Confirm the site remains usable when optional API keys and SMTP are not configured. | |
| ☐ | Review logs for startup errors and unexpected exceptions after the first sign-in. | |

## 4. Publisher configuration and public site

Use **Administration → Publisher Settings** (`/Admin/SiteSettings`). Refer to [Productization overview](README.md).

| Status | Check | Evidence / remarks |
|---|---|---|
| ☐ | Save a publisher/site name and confirm it remains after reload and service restart. | |
| ☐ | Upload a logo and favicon; confirm they display on public and admin pages. | |
| ☐ | Save a theme, colors, and font; confirm they render correctly on desktop and mobile widths. | |
| ☐ | Save navigation categories and order; confirm public navigation shows the selected categories in that order. | |
| ☐ | Review the homepage and available layouts; confirm the chosen layout fits this publisher’s content and branding. | |
| ☐ | Confirm category, author, article, search, and information pages load and display publisher-specific copy. | |
| ☐ | Review privacy, terms, and editorial-policy pages; replace setup notices with the publisher’s reviewed text before launch. | |
| ☐ | Configure livestream/language-edition links and confirm each link opens the intended destination. | |
| ☐ | If advertising is enabled, verify the publisher’s provider script, units, and placements on the intended page zones. | |
| ☐ | If custom CSS is used, save a small safe change and confirm it loads through `/site-theme.css`; then remove the test change. | |

## 5. Editorial workflow and media

| Status | Check | Evidence / remarks |
|---|---|---|
| ☐ | Create a draft with a category, author/reporter, summary, body text, and tags; save and reopen it. | |
| ☐ | Upload a featured image and inline/body image; confirm previews and saved images load after a refresh. | |
| ☐ | Edit an existing article; confirm the revision is saved and the article remains consistent. | |
| ☐ | Verify the intended author/editor/reviewer/fact-checker permissions using separate test accounts where available. | |
| ☐ | Exercise the configured submit, review, fact-check, approval, rejection, and publish transitions. Record any transitions not used by this newsroom. | |
| ☐ | Schedule a test article for a near-future time; confirm it publishes at the intended time and appears on public pages. | |
| ☐ | Pin/unpin a test article in the relevant homepage/latest placement; confirm the public result and configured capacity. | |
| ☐ | Confirm public homepage/category/latest pages refresh after a publish, edit, or deletion without waiting for the normal cache expiry. | |
| ☐ | If the newsroom uses discussions/comments, confirm an authorized staff member can add and view a discussion note. | |
| ☐ | Remove or unpublish test content and confirm it is no longer publicly visible where expected. | |

## 6. Email configuration (if used)

Configure **Publisher Settings → Email (SMTP)**. Use a test mailbox and the provider’s exact host, port, and security mode.

| Status | Check | Evidence / remarks |
|---|---|---|
| ☐ | Save the SMTP host, port, sender address/name, and the provider-specified security mode. | |
| ☐ | Save a test mailbox password; reload the page and confirm the password is not displayed. | |
| ☐ | Use **Send a test email to me**; confirm delivery in the inbox and check spam/junk if needed. | |
| ☐ | Confirm password-reset email flow works for a test account and the reset link points to the public hostname. | |
| ☐ | Restart the service and repeat a test send to confirm credentials decrypt after restart. | |
| ☐ | Record the SMTP security mode used, but do not record credentials. | |

## 7. WordPress REST migration (if used)

Use **Admin → WordPress Migration** (`/Admin/WordPressMigration`). See [WordPress REST import guide](../urdu/wordpress-rest-import.md). Test only with content the publisher is authorized to migrate.

| Status | Check | Evidence / remarks |
|---|---|---|
| ☐ | Select WordPress REST API and save the publisher’s WordPress base URL in the migration page. | |
| ☐ | If authentication is required, save a dedicated WordPress Application Password; confirm it is never shown back in the page. | |
| ☐ | Enable **Download featured and inline images** when the CMS server is permitted to fetch the source media. | |
| ☐ | Use the migration test/preview endpoint; confirm it returns expected article samples, dates, categories, and media URLs without importing. | |
| ☐ | Import a small sample (one to three articles) over a narrow date range; confirm titles, slugs, body content, authors, categories, tags, and dates. | |
| ☐ | Confirm featured images were downloaded during import and render on the CMS article. | |
| ☐ | Run **Process Inline Media** for the same date range; confirm inline images are stored locally and render in article content. | |
| ☐ | Run **Repair Featured Images** for the same range if any previously imported article has no featured image. | |
| ☐ | Repeat the small import; confirm existing WordPress source IDs are skipped rather than duplicated. | |
| ☐ | Confirm a failed/missing source image is logged and does not corrupt the article content. | |
| ☐ | Confirm the publisher understands that WXR uploads and other CMS adapters are not self-service yet; arrange bespoke migrations through the agreed developer SLA. | |

## 8. Optional upgrade rehearsal on a database copy

This is separate from the clean install. Use a disposable copy of a database at the documented baseline; do not rehearse rollback against a live customer database. Read [Production database upgrades](../production-sql/productize/README.md) first.

| Status | Check | Evidence / remarks |
|---|---|---|
| ☐ | Record the database migration history and confirm it matches the baseline required by the upgrade guide. | |
| ☐ | Create and verify a restorable backup of the database, uploaded media, encryption keys, and configuration. | |
| ☐ | Apply the installer-managed upgrade path, or the manual SQL bundle, but not both for the same release. | |
| ☐ | Confirm migrations complete and the site starts with existing publisher settings and accounts intact. | |
| ☐ | Confirm saved SMTP/TTS credentials remain usable after the upgrade; keep the original Data Protection keys. | |
| ☐ | If testing recovery, restore the backup to a disposable environment and verify the restored site before marking recovery complete. | |

## 9. Final review and sign-off

| Status | Check | Evidence / remarks |
|---|---|---|
| ☐ | Review every failed or N/A item; assign an owner and due date for each launch-blocking issue. | |
| ☐ | Confirm publisher branding, navigation, policies, email, ad settings, and optional integrations are configured for this customer. | |
| ☐ | Confirm support ownership and SLA for customer-specific migration or customization requests. | |
| ☐ | Confirm backups and encryption-key retention/restore responsibilities are understood by the operator. | |
| ☐ | Sign off that the release candidate is ready for this test publisher. | Name/date: |

## References

- [Fresh install, upgrade, recovery, and uninstall guide](installation.md)
- [Productization model and configuration boundaries](README.md)
- [Manual SQL upgrade and rollback guidance](../production-sql/productize/README.md)
- [Combined SQL upgrade bundle](../production-sql/productize/Combined_Upgrade.sql)
- [Combined SQL rollback bundle](../production-sql/productize/Combined_Rollback.sql)
- [WordPress REST migration setup and field mapping](../urdu/wordpress-rest-import.md)
- [Release bundle builder](../../tools/package-release.sh)

## Known boundaries to keep in mind

- One publisher is supported per application deployment and database; shared multi-tenant hosting is not the current model.
- WordPress REST is the current self-service migration approach. WXR upload and other CMS connectors are not yet self-service features.
- New page types, modules, and content structures may require development work.
- This checklist is a manual staging rehearsal. It does not replace backups, monitoring, or a separately planned regression-test suite.
