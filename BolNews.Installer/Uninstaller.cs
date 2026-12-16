using System.Text.RegularExpressions;

namespace CmsInstaller;

/// <summary>
/// Removes one website that this installer created: its service, Apache site, settings, encryption keys and (after a
/// backup offer and a typed confirmation) its database and users. Shared software (MariaDB, Apache, openssl) and other
/// websites are never touched, and files that were not created by the installer are left alone.
/// </summary>
public sealed class Uninstaller
{
    private readonly CancellationToken _ct;
    private readonly List<(string Title, string Status)> _results = new();
    private SiteNames _n = new("site");
    private string? _appDir;
    private string _dbHost = "127.0.0.1";
    private int _dbPort = 3306;
    private bool _localDb = true;
    private bool _dropDatabase;
    private bool _backupDatabase;
    private bool _removeWebsiteFiles;
    private string? _adminUser;
    private string? _adminPassword;
    private string? _backupFile;

    private static readonly Regex Marker = new(@"installer-site:\s*([a-z][a-z0-9_]{1,23})", RegexOptions.Compiled);

    public Uninstaller(CancellationToken ct) { _ct = ct; }

    // ---- discovery --------------------------------------------------------

    public static List<string> FindSites()
    {
        var ids = new SortedSet<string>(StringComparer.Ordinal);
        void Scan(string dir, string pattern)
        {
            try
            {
                if (!Directory.Exists(dir)) return;
                foreach (var file in Directory.GetFiles(dir, pattern))
                {
                    var m = Marker.Match(File.ReadAllText(file));
                    if (m.Success) ids.Add(m.Groups[1].Value);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* skip unreadable files */ }
        }
        Scan("/etc/systemd/system", "*.service");
        Scan("/etc/apache2/sites-available", "*.conf");
        try
        {
            if (Directory.Exists("/etc"))
                foreach (var dir in Directory.GetDirectories("/etc"))
                {
                    var name = Path.GetFileName(dir);
                    if (Regex.IsMatch(name, "^[a-z][a-z0-9_]{1,23}$") && File.Exists(Path.Combine(dir, name + ".env"))) ids.Add(name);
                }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return ids.ToList();
    }

    private void LoadDetails()
    {
        try
        {
            if (File.Exists(_n.ServicePath))
            {
                var m = Regex.Match(File.ReadAllText(_n.ServicePath), @"^WorkingDirectory=(.+)$", RegexOptions.Multiline);
                if (m.Success) _appDir = m.Groups[1].Value.Trim();
            }
            if (File.Exists(_n.EnvFile))
            {
                var env = Generators.ParseEnvFile(File.ReadAllText(_n.EnvFile));
                if (env.TryGetValue("ConnectionStrings__DefaultConnection", out var cs))
                {
                    var server = Regex.Match(cs, @"Server=([^;]+)", RegexOptions.IgnoreCase);
                    var port = Regex.Match(cs, @"Port=(\d+)", RegexOptions.IgnoreCase);
                    if (server.Success) _dbHost = server.Groups[1].Value.Trim();
                    if (port.Success) _dbPort = int.Parse(port.Groups[1].Value);
                }
                if (_appDir is null && env.TryGetValue("WordPressMedia__LocalRoot", out var wp) && wp.EndsWith("/wwwroot/wordpress", StringComparison.Ordinal))
                    _appDir = wp[..^"/wwwroot/wordpress".Length];
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* details are optional */ }
        _localDb = _dbHost.StartsWith('/') || _dbHost is "127.0.0.1" or "localhost" or "::1";
    }

    private IEnumerable<string> ApacheLogs()
    {
        try
        {
            return Directory.Exists("/var/log/apache2") ? Directory.GetFiles("/var/log/apache2", _n.Id + "-*") : Array.Empty<string>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Array.Empty<string>(); }
    }

    private IEnumerable<string> BackupFiles()
    {
        var found = new List<string>();
        foreach (var (dir, prefix) in new[] { ("/etc/apache2/sites-available", _n.Id + ".conf.backup-"), ("/etc/systemd/system", _n.Id + ".service.backup-") })
        {
            try { if (Directory.Exists(dir)) found.AddRange(Directory.GetFiles(dir, prefix + "*")); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return found;
    }

    // ---- questions --------------------------------------------------------

    public async Task<int> RunAsync()
    {
        Ui.Section("Which website do you want to remove?");
        var sites = FindSites();
        string id;
        if (sites.Count == 1)
        {
            Ui.Info($"Found one website created by this installer: {sites[0]}");
            id = Ui.Confirm("Remove it?", true) ? sites[0] : Ui.Ask("Database name of the website to remove", null, v => SiteNames.ValidateDatabaseName(v.ToLowerInvariant()));
        }
        else if (sites.Count > 1)
        {
            var labels = sites.Append("Another one (I will type its name)").ToList();
            var pick = Ui.Choose("Websites created by this installer:", labels);
            id = pick < sites.Count ? sites[pick] : Ui.Ask("Database name of the website to remove", null, v => SiteNames.ValidateDatabaseName(v.ToLowerInvariant()));
        }
        else
        {
            Ui.Warn("No website created by this installer was found.");
            id = Ui.Ask("Database name of the website to remove (or type q to quit)", null,
                v => v.Equals("q", StringComparison.OrdinalIgnoreCase) ? null : SiteNames.ValidateDatabaseName(v.ToLowerInvariant()));
            if (id.Equals("q", StringComparison.OrdinalIgnoreCase)) throw new UserQuitException();
        }
        _n = new SiteNames(id.ToLowerInvariant());
        Shell.SetLog($"/var/log/{_n.Id}-uninstaller.log");
        Shell.Log($"Uninstaller started for '{_n.Id}'");
        LoadDetails();

        ShowInventory();
        AskOptions();

        Ui.Section("Final confirmation");
        Ui.Warn("This cannot be undone." + (_dropDatabase ? " All articles, users and settings in the database will be deleted." : string.Empty));
        TypedConfirm(_n.Id);

        var steps = new List<(string Title, Func<Task<StepResult>> Run)>
        {
            ("Stop and remove the website service", RemoveService),
            ("Remove the Apache site", RemoveApacheSite),
            ("Remove the database and its users", RemoveDatabase),
            ("Remove the settings and encryption keys", RemoveConfiguration),
            ("Remove the website files", RemoveWebsiteFiles),
            ("Clean up logs and backup copies", CleanUp),
        };
        for (var i = 0; i < steps.Count; i++)
            if (!await RunStep(i + 1, steps.Count, steps[i].Title, steps[i].Run)) { PrintSummary(false); return 1; }
        PrintSummary(true);
        return _results.Any(r => r.Status.StartsWith("SKIPPED", StringComparison.Ordinal)) ? 1 : 0;
    }

    private static string Mark(bool present) => present ? "found    " : "not found";

    private void ShowInventory()
    {
        Ui.Section($"What belongs to \"{_n.Id}\"");
        Ui.Info($"{Mark(File.Exists(_n.ServicePath))}  Service            {_n.ServicePath}");
        Ui.Info($"{Mark(File.Exists(_n.VhostPath))}  Apache site        {_n.VhostPath}");
        Ui.Info($"{Mark(Directory.Exists(_n.ConfigDir))}  Settings and keys  {_n.ConfigDir}   (includes the API keys)");
        Ui.Info($"{Mark(Directory.Exists(_n.StateDir))}  Encryption keys    {_n.StateDir}");
        Ui.Info($"          Database           {_n.Id} with users {_n.AppUser} and {_n.MigratorUser}   ({(_localDb ? "on this server" : _dbHost)})");
        if (_appDir is not null) Ui.Info($"{Mark(Directory.Exists(_appDir))}  Website files      {_appDir}   (asked about separately)");
        Ui.Info($"          Logs and copies    {ApacheLogs().Count()} Apache log files, {BackupFiles().Count()} backup copies");
        Ui.Hint("MariaDB, Apache and other websites on this server are not touched.");
    }

    private void AskOptions()
    {
        Ui.Section("Options");
        _dropDatabase = Ui.Confirm($"Delete the database \"{_n.Id}\" and its users?", true);
        if (_dropDatabase)
        {
            if (_localDb)
                _backupDatabase = Ui.Confirm("Save a compressed backup of the database first? (recommended)", true);
            else
                Ui.Warn("The database is on another server and cannot be backed up from here. Make sure you have your own backup.");
            if (!_localDb)
            {
                Ui.Info("Deleting it needs the login of a database administrator (used only now, not saved).");
                _adminUser = Ui.Ask("Database administrator user name");
                _adminPassword = Ui.AskSecret("Database administrator password");
            }
        }
        if (_appDir is not null && Directory.Exists(_appDir))
        {
            Ui.Line();
            Ui.Info($"The website files in {_appDir} were copied there by you, including uploaded images.");
            _removeWebsiteFiles = Ui.Confirm("Delete them as well?", false);
        }
    }

    private static void TypedConfirm(string expected)
    {
        while (true)
        {
            var typed = Ui.AskOptional($"Type {expected} to continue, or q to cancel");
            if (typed.Equals("q", StringComparison.OrdinalIgnoreCase)) throw new UserQuitException();
            if (typed == expected) return;
            Ui.Warn("That does not match.");
        }
    }

    // ---- steps ------------------------------------------------------------

    private async Task<bool> RunStep(int index, int total, string title, Func<Task<StepResult>> action)
    {
        while (true)
        {
            _ct.ThrowIfCancellationRequested();
            Ui.Section($"Step {index} of {total}: {title}");
            Shell.Log($"STEP {index}/{total} {title}");
            try
            {
                var r = await action();
                _results.Add((title, r == StepResult.Done ? "done" : "nothing to remove"));
                return true;
            }
            catch (Exception ex) when (ex is OperationCanceledException or InputClosedException or UserQuitException) { throw; }
            catch (Exception ex)
            {
                Shell.Log("ERROR " + ex);
                Ui.Fail(ex.Message);
                if (ex is InstallException { Hint: not null } ie) Ui.Info(ie.Hint!);
                var choice = Ui.Choose("What would you like to do?", new[] { "Try this step again", "Skip this step and continue", "Stop" });
                if (choice == 0) continue;
                if (choice == 1) { _results.Add((title, "SKIPPED after an error")); return true; }
                _results.Add((title, "FAILED"));
                return false;
            }
        }
    }

    private bool IsOurs(string path)
    {
        try { return File.Exists(path) && Marker.Match(File.ReadAllText(path)) is { Success: true } m && m.Groups[1].Value == _n.Id; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private async Task<StepResult> RemoveService()
    {
        var present = File.Exists(_n.ServicePath);
        if (present && !IsOurs(_n.ServicePath))
        {
            Ui.Warn($"{_n.ServicePath} was not created by this installer, so it is left alone.");
            return StepResult.Skipped;
        }
        await Shell.RunAsync("systemctl", new[] { "stop", _n.ServiceName }, ct: _ct);
        await Shell.RunAsync("systemctl", new[] { "disable", _n.ServiceName }, ct: _ct);
        if (!present) { Ui.Info("No service file was found."); return StepResult.Skipped; }
        FileWriter.DeleteFile(_n.ServicePath);
        await Shell.RunAsync("systemctl", new[] { "daemon-reload" }, ct: _ct);
        await Shell.RunAsync("systemctl", new[] { "reset-failed", _n.ServiceName }, ct: _ct);
        Ui.Good($"Service {_n.ServiceName} stopped and removed.");
        return StepResult.Done;
    }

    private async Task<StepResult> RemoveApacheSite()
    {
        var present = File.Exists(_n.VhostPath);
        if (present && !IsOurs(_n.VhostPath))
        {
            Ui.Warn($"{_n.VhostPath} was not created by this installer, so it is left alone.");
            return StepResult.Skipped;
        }
        if (!present) { Ui.Info("No Apache site file was found."); return StepResult.Skipped; }
        await Shell.RunAsync("a2dissite", new[] { _n.Id }, ct: _ct);
        FileWriter.DeleteFile(_n.VhostPath);
        var test = await Shell.RunAsync(Shell.Which("apache2ctl") ?? "apache2ctl", new[] { "configtest" }, ct: _ct);
        if (test.Ok) await Shell.RunAsync("systemctl", new[] { "reload", "apache2" }, ct: _ct);
        else Ui.Warn("Apache's configuration test reports a problem that is not from this site. Apache was not reloaded: " + Shell.Tail(test.Output, 300));
        Ui.Good($"Apache site \"{_n.Id}\" removed. Other sites were not changed.");
        return StepResult.Done;
    }

    private async Task<StepResult> RemoveDatabase()
    {
        if (!_dropDatabase) { Ui.Info("You chose to keep the database."); return StepResult.Skipped; }

        var statements = new List<string> { $"DROP DATABASE IF EXISTS `{_n.Id}`" };
        var hosts = _localDb ? new[] { "localhost", "127.0.0.1" } : new[] { "%" };
        foreach (var user in new[] { _n.AppUser, _n.MigratorUser })
            foreach (var host in hosts)
                statements.Add($"DROP USER IF EXISTS '{Generators.EscapeSql(user)}'@'{Generators.EscapeSql(host)}'");
        statements.Add("FLUSH PRIVILEGES");

        if (_localDb)
        {
            if (Shell.Which("mariadb") is null && Shell.Which("mysql") is null)
            {
                Ui.Warn("No MariaDB client was found, so the database could not be removed here.");
                return StepResult.Skipped;
            }
            if (_backupDatabase)
            {
                var dump = Shell.Which("mariadb-dump") ?? Shell.Which("mysqldump");
                if (dump is null) throw new InstallException("The backup tool (mariadb-dump) was not found, so nothing was deleted.", "Install mariadb-client, or choose to skip the backup.");
                _backupFile ??= $"/root/{_n.Id}-backup-{DateTime.Now:yyyyMMdd-HHmmss}.sql";
                var args = new List<string> { "--single-transaction", "--routines", "--events", "--result-file=" + _backupFile, _n.Id };
                var d = await Shell.RunAsync(dump, args, ct: _ct, timeoutSeconds: 3600);
                if (!d.Ok) throw new InstallException("The backup failed, so nothing was deleted.", Shell.Tail(d.Output, 500));
                await Shell.RunAsync("gzip", new[] { "-f", _backupFile }, ct: _ct);
                await Shell.RunAsync("chmod", new[] { "600", _backupFile + ".gz" }, ct: _ct);
                Ui.Good($"Backup saved to {_backupFile}.gz (readable by root only).");
            }

            if (Shell.DryRun) { Ui.Hint("[dry run] would drop the database and users."); return StepResult.Done; }
            var client = Shell.Which("mariadb") ?? Shell.Which("mysql")!;
            var result = await Shell.RunAsync(client, new[] { "--protocol=socket" }, stdin: string.Join(";\n", statements) + ";\n", ct: _ct, timeoutSeconds: 300);
            if (!result.Ok) throw new InstallException("The database could not be removed.", Shell.Tail(result.Output, 500));
        }
        else
        {
            if (Shell.DryRun) { Ui.Hint("[dry run] would drop the database and users on the remote server."); return StepResult.Done; }
            await DatabaseSetup.RunSqlAsync(DatabaseSetup.AdminConnection(_dbHost, _dbPort, _adminUser ?? string.Empty, _adminPassword ?? string.Empty), statements);
        }
        Ui.Good($"Database \"{_n.Id}\" and its users removed.");
        return StepResult.Done;
    }

    private Task<StepResult> RemoveConfiguration()
    {
        var removed = false;
        foreach (var dir in new[] { _n.ConfigDir, _n.StateDir })
        {
            if (!Directory.Exists(dir)) continue;
            // Safety: only folders named after this site, directly under /etc or /var/lib.
            var parent = Path.GetDirectoryName(dir);
            if (Path.GetFileName(dir) != _n.Id || (parent != "/etc" && parent != "/var/lib")) { Ui.Warn($"Skipping unexpected folder {dir}."); continue; }
            FileWriter.DeleteDirectory(dir);
            Ui.Good($"Removed {dir}");
            removed = true;
        }
        return Task.FromResult(removed ? StepResult.Done : StepResult.Skipped);
    }

    private Task<StepResult> RemoveWebsiteFiles()
    {
        if (!_removeWebsiteFiles || _appDir is null) { Ui.Info("The website files are kept."); return Task.FromResult(StepResult.Skipped); }
        var full = Path.GetFullPath(_appDir).TrimEnd('/');
        var depth = full.Split('/', StringSplitOptions.RemoveEmptyEntries).Length;
        var info = AppLocator.Inspect(full);
        if (depth < 3 || info is null)
        {
            Ui.Warn($"{full} does not look like a published website folder, so it is left alone.");
            return Task.FromResult(StepResult.Skipped);
        }
        FileWriter.DeleteDirectory(full);
        Ui.Good($"Removed {full}");
        return Task.FromResult(StepResult.Done);
    }

    private Task<StepResult> CleanUp()
    {
        foreach (var file in ApacheLogs().Concat(BackupFiles()).Append(_n.LogPath))
        {
            try { FileWriter.DeleteFile(file); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Ui.Warn($"Could not delete {file}: {ex.Message}"); }
        }
        Ui.Good("Apache logs, installer log and backup copies of replaced files removed.");
        return Task.FromResult(StepResult.Done);
    }

    private void PrintSummary(bool allDone)
    {
        Ui.Title(allDone ? "Uninstall finished" : "Uninstall stopped");
        foreach (var (title, status) in _results)
        {
            var line = $"{title}: {status}";
            if (status == "FAILED" || status.StartsWith("SKIPPED", StringComparison.Ordinal)) Ui.Warn(line); else Ui.Good(line);
        }
        Ui.Line();
        if (!allDone)
        {
            Ui.Info("Nothing more was changed. Run the uninstaller again to continue.");
            return;
        }
        if (_backupFile is not null) Ui.Info($"Your database backup: {_backupFile}.gz");
        Ui.Info($"The uninstall log is kept at /var/log/{_n.Id}-uninstaller.log (delete it yourself when you no longer need it).");
        Ui.Line();
        Ui.Info("Shared software was left installed because other websites may use it. To remove it too:");
        Ui.Info("  sudo apt-get purge apache2        (only if nothing else uses Apache)");
        Ui.Info("  sudo apt-get purge mariadb-server (WARNING: deletes every database on this server)");
    }
}
