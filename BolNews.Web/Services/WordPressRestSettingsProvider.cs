using BolNews.Application.DTOs;
using BolNews.Application.Interfaces;
using BolNews.Domain.Entities;
using BolNews.Persistence.Context;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace BolNews.Web.Services;

public sealed class WordPressRestSettingsProvider : IWordPressRestSettingsProvider
{
    private const string UrlKey = "WordPressMigration.Rest.BaseUrl";
    private const string UsernameKey = "WordPressMigration.Rest.Username";
    private const string PasswordKey = "WordPressMigration.Rest.ApplicationPassword";
    private const string DownloadRemoteMediaKey = "WordPressMigration.Rest.DownloadRemoteMedia";
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public WordPressRestSettingsProvider(AppDbContext db, IDataProtectionProvider protectionProvider)
    {
        _db = db;
        _protector = protectionProvider.CreateProtector("BolNews.WordPressMigration.ApplicationPassword.v1");
    }

    public async Task<WordPressRestConnectionSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        var values = await _db.SiteSettings.AsNoTracking()
            .Where(x => x.Key == UrlKey || x.Key == UsernameKey || x.Key == PasswordKey || x.Key == DownloadRemoteMediaKey)
            .ToDictionaryAsync(x => x.Key, x => x.Value, cancellationToken);

        string? password = null;
        if (values.TryGetValue(PasswordKey, out var protectedPassword) && !string.IsNullOrWhiteSpace(protectedPassword))
        {
            try { password = _protector.Unprotect(protectedPassword); }
            catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or FormatException)
            {
                throw new InvalidOperationException("The saved WordPress application password cannot be decrypted. Please save it again.", ex);
            }
        }

        return new WordPressRestConnectionSettings
        {
            BaseUrl = values.GetValueOrDefault(UrlKey) ?? string.Empty,
            Username = values.GetValueOrDefault(UsernameKey),
            ApplicationPassword = password,
            DownloadRemoteMedia = !values.TryGetValue(DownloadRemoteMediaKey, out var allowRemote) || !bool.TryParse(allowRemote, out var configuredAllowRemote) || configuredAllowRemote
        };
    }

    public async Task SaveAsync(WordPressRestConnectionSettings settings, string? updatedBy, CancellationToken cancellationToken = default)
    {
        var normalizedUrl = settings.BaseUrl.Trim().TrimEnd('/');
        if (!Uri.TryCreate(normalizedUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            throw new ArgumentException("Enter a valid WordPress site URL starting with http:// or https://.", nameof(settings));

        await SaveValueAsync(UrlKey, normalizedUrl, updatedBy, cancellationToken);
        await SaveValueAsync(UsernameKey, settings.Username?.Trim() ?? string.Empty, updatedBy, cancellationToken);
        await SaveValueAsync(DownloadRemoteMediaKey, settings.DownloadRemoteMedia.ToString(), updatedBy, cancellationToken);
        if (!string.IsNullOrWhiteSpace(settings.ApplicationPassword))
            await SaveValueAsync(PasswordKey, _protector.Protect(settings.ApplicationPassword.Trim()), updatedBy, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task SaveValueAsync(string key, string value, string? updatedBy, CancellationToken cancellationToken)
    {
        var entry = await _db.SiteSettings.FirstOrDefaultAsync(x => x.Key == key, cancellationToken);
        if (entry == null)
        {
            entry = new SiteSetting { Key = key };
            _db.SiteSettings.Add(entry);
        }
        entry.Value = value;
        entry.UpdatedAt = DateTime.UtcNow;
        entry.UpdatedBy = updatedBy;
    }
}
