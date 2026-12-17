#!/usr/bin/env python3
"""Builds docs/production-sql/productize/Combined_Upgrade.sql and Combined_Rollback.sql for the current BOL production
database: the publisher customization migrations only, each wrapped so the script can be re-run safely.

Usage:  python3 tools/build-production-sql.py
Reads   Combined_Upgrade_FromInternalLinkRules.sql / Combined_Rollback_FromInternalLinkRules.sql (every migration since
        20261018132435_AddArticleInternalLinkRules, as plain SQL)
Skips   migrations production already has (LiveEvents, ElectionCards, LiveEventIntro, SiteSettings, Polls, UrlRedirects).
"""
import re, pathlib

DIR = pathlib.Path(__file__).resolve().parent.parent / "docs" / "production-sql" / "productize"
ALREADY_ON_PRODUCTION = {
    "20261029000000_AddLiveEvents", "20261030000000_AddLiveEventElectionCards", "20261103000000_AddLiveEventIntro",
    "20261104000000_AddSiteSettings", "20261105000000_AddPolls",
}
BASELINE = "20261105000000_AddPolls"      # newest migration production must already have
D = "$$"

def statements(text):
    """Split SQL into statements (a statement ends with ';' at the end of a line). Comments and transaction control are dropped."""
    out, cur = [], []
    for line in text.replace("\r\n", "\n").split("\n"):
        s = line.strip()
        if not cur and (not s or s.startswith("--")):
            continue
        cur.append(line)
        if s.endswith(";"):
            stmt = "\n".join(cur).strip()
            cur = []
            if re.fullmatch(r"(START TRANSACTION|COMMIT);", stmt, re.I):
                continue
            out.append(stmt)
    assert not cur, "unterminated statement: " + "\n".join(cur)[:200]
    return out

def units(text, marker):
    """Group statements into migrations; each group ends with the statement that matches `marker` (it carries the migration id)."""
    groups, cur = [], []
    for st in statements(text):
        m = re.search(marker, st, re.S)
        if m and "__EFMigrationsHistory" in st:
            groups.append((m.group(1), cur)); cur = []
        else:
            cur.append(st)
    assert not cur, "statements after the last migration marker"
    return groups

def wrap(blocks, guard_exists, header, footer):
    lines = [header, "DROP PROCEDURE IF EXISTS `ProductizeMigrationsScript`;", f"DELIMITER {D}", f"CREATE PROCEDURE `ProductizeMigrationsScript`()", "BEGIN"]
    lines.append(f"""    IF NOT EXISTS (SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '{BASELINE}') THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Stopped: this database does not have {BASELINE} in __EFMigrationsHistory. Nothing was changed.';
    END IF;
""")
    for mid, stmts, tail in blocks:
        cond = f"`MigrationId` = '{mid}'"
        lines.append(f"    IF {'EXISTS' if guard_exists else 'NOT EXISTS'} (SELECT 1 FROM `__EFMigrationsHistory` WHERE {cond}) THEN")
        for st in stmts + [tail]:
            assert D not in st
            lines.append("\n".join("        " + l if l.strip() else l for l in st.split("\n")))
        lines.append("    END IF;\n")
    lines += [f"END{D}", "DELIMITER ;", "", "CALL `ProductizeMigrationsScript`();", "DROP PROCEDURE `ProductizeMigrationsScript`;", footer]
    return "\n".join(lines) + "\n"

# ---- upgrade
up = units((DIR / "Combined_Upgrade_FromInternalLinkRules.sql").read_text(encoding="utf-8"), r"VALUES\s*\('([^']+)'")
up = [(i, s) for i, s in up if i not in ALREADY_ON_PRODUCTION]
blocks = [(i, s, f"INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`) VALUES ('{i}', '8.0.25');") for i, s in up]
(DIR / "Combined_Upgrade.sql").write_text(wrap(blocks, False,
f"""-- Productize line: UPGRADE for the BOL production database ({len(blocks)} migrations).
-- Requires the history through {BASELINE} (LiveEvents, SiteSettings, Polls and UrlRedirects already applied).
-- MySQL / MariaDB. Take a verified backup first. Safe to re-run: each migration is skipped when it is already in
-- __EFMigrationsHistory, and the script stops with a message (changing nothing) if the baseline is missing.
-- Run it with a client that understands DELIMITER (mysql / mariadb command line, MySQL Workbench, HeidiSQL, DBeaver).
-- After it, run Production_Seed_BolNews_Pages.sql (BOL only) to load the About / Contact / Privacy... pages.
SET NAMES utf8mb4;
""", "SELECT `MigrationId` FROM `__EFMigrationsHistory` ORDER BY `MigrationId` DESC LIMIT 20;"), encoding="utf-8")

# ---- rollback (reverse order)
rb = units((DIR / "Combined_Rollback_FromInternalLinkRules.sql").read_text(encoding="utf-8"), r"`MigrationId`\s*=\s*'([^']+)'")
rb = [(i, s) for i, s in rb if i not in ALREADY_ON_PRODUCTION]
blocks = [(i, s, f"DELETE FROM `__EFMigrationsHistory` WHERE `MigrationId` = '{i}';") for i, s in rb]
(DIR / "Combined_Rollback.sql").write_text(wrap(blocks, True,
f"""-- Productize line: ROLLBACK of Combined_Upgrade.sql ({len(blocks)} migrations, newest first).
-- Drops everything the upgrade added (SiteProfiles, AdPlacements, the new columns). Any publisher settings, ad placements
-- and Publisher Settings edits are lost: restore from your backup if you need them. Safe to re-run: a migration is only
-- rolled back while it is still in __EFMigrationsHistory.
SET NAMES utf8mb4;
""", "SELECT `MigrationId` FROM `__EFMigrationsHistory` ORDER BY `MigrationId` DESC LIMIT 20;"), encoding="utf-8")
print("upgrade:", [i for i, *_ in [(x[0],) for x in up]]); print("rollback:", [i for i, _ in rb])
