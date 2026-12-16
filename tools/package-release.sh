#!/usr/bin/env bash
# Builds a customer-ready bundle: the website and the installer, both self-contained for Linux, so the
# customer's server needs no .NET installation at all.
#
# Usage:  tools/package-release.sh [runtime-id] [output-folder]
#         tools/package-release.sh linux-x64 ./release
set -euo pipefail
RID="${1:-linux-x64}"
OUT="${2:-./release}"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$ROOT_DIR"

if [[ "$OUT" = /* ]]; then
  OUT="$(realpath -m -- "$OUT")"
else
  OUT="$(realpath -m -- "$ROOT_DIR/$OUT")"
fi

if [[ "$OUT" == "/" || "$OUT" == "$ROOT_DIR" ]] || [[ "$ROOT_DIR/" == "$OUT/"* ]]; then
  echo "Refusing unsafe release output path: $OUT" >&2
  exit 2
fi

MARKER="$OUT/.cms-release-output"
if [[ -e "$OUT" && ! -f "$MARKER" ]]; then
  if [[ -n "$(find "$OUT" -mindepth 1 -maxdepth 1 -print -quit)" ]]; then
    echo "Output folder exists and is not a CMS release folder: $OUT" >&2
    echo "Choose an empty folder or a folder previously created by this script." >&2
    exit 2
  fi
fi

mkdir -p "$OUT"
if [[ -f "$MARKER" ]]; then
  rm -rf -- "$OUT/website" "$OUT/installer" "$OUT/docs" "$OUT/INSTALL.txt" "$OUT/cms-release.tar.gz" "$OUT/.cms-release.tar.gz.tmp"
fi
touch "$MARKER"

NPM_CACHE="$OUT/.npm-cache-$RANDOM-$RANDOM"
cleanup() {
  rm -f -- "$OUT/.cms-release.tar.gz.tmp"
  rm -rf -- "$NPM_CACHE"
}
trap cleanup EXIT

echo "Publishing the website ($RID, self-contained)..."
if command -v python3 >/dev/null 2>&1; then
  PYTHON=(python3)
elif command -v python >/dev/null 2>&1; then
  PYTHON=(python)
elif command -v py >/dev/null 2>&1; then
  PYTHON=(py -3)
else
  echo "Python 3 is required to generate the RTL stylesheets. Install Python 3 or set PATH to include python3, python, or py." >&2
  exit 1
fi
"${PYTHON[@]}" tools/build-rtl-css.py
(cd "tools/css-editor" && npm_config_cache="$NPM_CACHE" npm_config_logs_dir="$NPM_CACHE/logs" npm ci && npm_config_cache="$NPM_CACHE" npm_config_logs_dir="$NPM_CACHE/logs" npm run build)
dotnet publish BolNews.Web/BolNews.Web.csproj -c Release -r "$RID" --self-contained true -o "$OUT/website"

echo "Publishing the installer ($RID, self-contained)..."
dotnet publish BolNews.Installer/BolNews.Installer.csproj -c Release -r "$RID" --self-contained true -o "$OUT/installer"

cat > "$OUT/INSTALL.txt" <<'TXT'
Installing the CMS on a Debian or Ubuntu server
================================================
1. Copy this whole folder to the server (for example with scp), then unpack it if it is an archive.
2. Copy the "website" folder to where the site should live, for example:
       sudo mkdir -p /var/www/aspnetapp
       sudo cp -r website/. /var/www/aspnetapp/
3. Start the installer and answer the questions:
       sudo chmod +x installer/cms-installer
       sudo ./installer/cms-installer
   (Add --dry-run to rehearse it first without changing anything.)

The installer installs MariaDB and Apache if they are missing, creates the database and its users, saves the
settings and API keys in a protected file, and creates the Apache site and the service.

Release documentation is in docs/productization/. Manual production SQL upgrade and rollback scripts are in
docs/production-sql/productize/; installer-managed deployments should use the installer upgrade procedure instead.
TXT

mkdir -p "$OUT/docs/productization" "$OUT/docs/production-sql/productize"
cp docs/productization/README.md docs/productization/installation.md "$OUT/docs/productization/"
cp docs/production-sql/productize/README.md \
  docs/production-sql/productize/Combined_Upgrade.sql \
  docs/production-sql/productize/Combined_Rollback.sql \
  "$OUT/docs/production-sql/productize/"

(cd "$OUT" && tar czf .cms-release.tar.gz.tmp website installer docs INSTALL.txt)
mv "$OUT/.cms-release.tar.gz.tmp" "$OUT/cms-release.tar.gz"
echo "Done. Bundle: $OUT/cms-release.tar.gz"
