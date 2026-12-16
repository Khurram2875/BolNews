# Fresh installation

The `cms-installer` program (project `BolNews.Installer`) sets up a complete website on a **Debian or Ubuntu** server. It asks every question first, then installs and configures everything and checks that the site answers.

## What it does

1. Detects the published website folder (the one that holds the `.dll`, its `.runtimeconfig.json` and `wwwroot`).
2. Checks the .NET runtime. With a self-contained website nothing needs installing; otherwise it installs `aspnetcore-runtime-8.0` through apt.
3. Installs **MariaDB** if no MariaDB/MySQL server is present, and starts it.
4. Creates the database and two users limited to it (no global privileges): `<name>_app` (data access, used by the website) and `<name>_migrator` (all rights on this one database, for upgrades). On the same server it logs in as the system administrator through the local socket, so no manual SQL is needed. Passwords are generated randomly.
5. Creates the tables, seeds defaults, sets the site language and creates the first CMS administrator.
6. Installs **Apache** if missing and enables `proxy`, `proxy_http`, `headers` (and `ssl` when HTTPS is chosen).
7. Writes `/etc/apache2/sites-available/<name>.conf` and enables it. It runs `apache2ctl configtest` first; if Apache rejects it, the new site is removed again and other sites stay untouched. Existing files are never overwritten without asking (a backup is kept).
8. Writes the secure settings file `/etc/<name>/<name>.env` (mode 600, root only): the connection string, `DataProtection__KeyPath`, public address and every API key the user chose to save (Gemini, ChatGPT, RapidAPI, Weather, Forex, optional SMTP). Keys that were skipped appear as commented placeholders.
9. Creates `/etc/systemd/system/<name>.service` on a free local port, starts it and waits until the site answers.

`<name>` is the database name (lower-case, 2 to 24 characters). The product name never appears in anything the installer creates.

## Requirements

- Debian or Ubuntu with internet access (or a local apt mirror), run as root (`sudo`).
- The published website copied to a folder such as `/var/www/aspnetapp/` **before** starting the installer.

## Steps

```sh
tools/package-release.sh linux-x64 ./release      # on the build machine
# copy release/cms-release.tar.gz to the server and unpack it, then:
sudo mkdir -p /var/www/aspnetapp && sudo cp -r website/. /var/www/aspnetapp/
sudo ./installer/cms-installer                    # add --dry-run to rehearse without changing anything
```

Options: `--app-dir /var/www/aspnetapp` skips the folder search; `--dry-run` asks the questions and prints every command and file it would create.

The installer does not close unexpectedly: typing mistakes are asked again, a failed step offers *try again / skip (optional steps) / stop*, Ctrl+C stops cleanly, and every run is logged to `/var/log/<name>-installer.log` (no passwords). It can be run again safely: users and files are updated in place and already-saved API keys can be kept by pressing Enter.

## Encryption keys

`DataProtection__KeyPath` points to `/var/lib/<name>/keys`, owned by the service account. This keeps login cookies and the encrypted TTS provider key valid across restarts. Back this folder up with the database.

## Connection string

The installer stores the connection string in the settings file `/etc/<name>/<name>.env` as `ConnectionStrings__DefaultConnection` (environment variables override `appsettings*.json`). The upgrade user's connection is kept separately in `/etc/<name>/<name>-migrator.env`, which the website never reads. Do not copy production credentials into customer-specific source branches.

## Updating an existing installation

The web application does not apply schema migrations at normal startup. For an installer-managed Linux site, the guided installer applies pending migrations using the database's separate migrator account. Update the published website files, then rerun the installer for the same site and database name.

Before an upgrade, make a restorable backup and keep the previous release bundle available. Example for a local MariaDB installation (replace the two values with the actual database name and application directory):

```sh
NAME=acme_news
APP_DIR=/var/www/acme_news
BACKUP_DIR="/root/${NAME}-pre-upgrade-$(date +%Y%m%d-%H%M%S)"
sudo install -d -m 700 "$BACKUP_DIR"
sudo mariadb-dump --single-transaction --routines --events --add-drop-database --databases "$NAME" --result-file="$BACKUP_DIR/database.sql"
sudo tar -czf "$BACKUP_DIR/application.tar.gz" -C "$APP_DIR" .
sudo tar -czf "$BACKUP_DIR/encryption-keys.tar.gz" -C "/var/lib/$NAME" keys
sudo tar -czf "$BACKUP_DIR/system-config.tar.gz" -C /etc "$NAME" "apache2/sites-available/$NAME.conf" "systemd/system/$NAME.service"
sudo chmod -R go-rwx "$BACKUP_DIR"
```

The database dump includes `DROP DATABASE` and `CREATE DATABASE` statements so it can restore the database as a whole. Store a copy of the backup off the server. For a remote database, use the database provider's consistent backup and restore process instead of the local `mariadb-dump` command. Keep the encryption keys with the database: the keys protect saved provider credentials and existing login cookies.

To deploy, unpack the new release outside the live application directory, then:

```sh
sudo systemctl stop "$NAME"
sudo rsync -a --delete --exclude='/wwwroot/uploads/***' /path/to/release/website/ "$APP_DIR/"  # install rsync first if needed
sudo /path/to/release/installer/cms-installer --app-dir "$APP_DIR"
```

The installer will ask for the same site and database name, apply pending migrations, recreate the database users with new passwords, write the matching settings, restart the service, and check that it answers. For remote databases, provide the database administrator login again. Existing site branding and the initial administrator password are retained. Custom environment settings in the existing site settings file are preserved when the installer reruns; its own database, email, and API-key settings are refreshed by the answers you provide. The installer's initial administrator account is reused if its email already exists; rerunning does not reset that account's password.

After the installer succeeds, check the site homepage, `/health`, admin login, media, and one representative editorial workflow. Keep the site paused if a migration or health check fails; inspect the installer log and `sudo journalctl -u "$NAME" -n 100 --no-pager` before retrying.

### Restoring a pre-upgrade backup

Set `NAME`, `APP_DIR`, and `BACKUP_DIR` to the same values used for the backup. The database restore replaces the named database, so verify the backup path before running these commands:

```sh
sudo systemctl stop "$NAME"
sudo mv "$APP_DIR" "${APP_DIR}.failed-$(date +%Y%m%d-%H%M%S)"
sudo install -d "$APP_DIR"
sudo tar -xzf "$BACKUP_DIR/application.tar.gz" -C "$APP_DIR"
sudo tar -xzf "$BACKUP_DIR/system-config.tar.gz" -C /etc
sudo tar -xzf "$BACKUP_DIR/encryption-keys.tar.gz" -C "/var/lib/$NAME"
sudo cat "$BACKUP_DIR/database.sql" | sudo mariadb
sudo systemctl daemon-reload
sudo systemctl start "$NAME"
```

If the dump was compressed, use `sudo gzip -dc "$BACKUP_DIR/database.sql.gz" | sudo mariadb` for the database step. For remote databases, restore through the provider's procedure. Check that the service user can read the restored files, then verify the site. Keep the failed release and backup until the restored site is confirmed healthy.

## Recovery and reruns

The installer uses `CREATE DATABASE IF NOT EXISTS` and can rerun migrations. If a previous installer run stopped while upgrading a newly created but otherwise empty database, the installer detects the EF migration metadata without CMS tables, removes that incomplete metadata, and retries fresh schema creation. It resets the selected application database user's password to the value entered in that run. If the selected database contains application tables or data, do not run a fresh-install flow against it without a verified backup. The initial Admin account is reused if the entered email already exists; its password is not reset by a rerun.

If a fresh installation stops after creating the database, rerun using the same database name. If it fails while applying migrations, inspect the error and database migration history before manually changing schema. Back up the database before retrying after any schema migration has started. For an update to an existing installation, follow the backup and upgrade procedure above.

## Operational security

- Restrict database network access to the CMS hosts and use TLS when the DB server is remote.
- Use a unique, high-entropy password for the DB application user and CMS administrator.
- On a local database the users are created only for `localhost` and `127.0.0.1`. When you choose a remote database server you decide the allowed host (default `%`); restrict it where you can.
- Keep the installer available only to deployment operators; remove temporary installer copies after installation if they are not part of the release process.

## Removing a website (uninstaller)

Run the same installer folder with `--uninstall` (add `--dry-run` to preview):

```
sudo ./cms-installer --uninstall
```

It finds websites created by the installer, lists everything that belongs to the chosen one, and asks you to type the database name before deleting. It removes the systemd service, the Apache site (after `configtest`, then reload), `/etc/<name>/` (settings, API keys, TLS) and `/var/lib/<name>/` (encryption keys), the database and its four accounts (with an optional compressed backup in `/root`), Apache logs and installer backup copies. Website files are removed only if you say yes. MariaDB, Apache and other sites are never touched.

## Gemini key (grammar check)

The Gemini key is optional. A publisher can add or remove it under **Publisher Settings > AI writing tools**; it is stored encrypted in the database and takes priority over `Gemini__ApiKey` in the environment file (the website cannot write that root-only file). Without any key the grammar button is hidden.
