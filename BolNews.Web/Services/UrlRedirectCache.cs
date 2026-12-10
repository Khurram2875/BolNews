using BolNews.Domain.Entities;
using BolNews.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace BolNews.Web.Services;

public sealed class UrlRedirectCache(IMemoryCache cache)
{
    private const string CacheKey = "url-redirects-v1";

    public async Task<IReadOnlyDictionary<string, UrlRedirect>> GetAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey, out IReadOnlyDictionary<string, UrlRedirect>? cached) && cached is not null)
            return cached;

        var items = await db.UrlRedirects.AsNoTracking()
            .Where(x => x.IsEnabled)
            .ToListAsync(cancellationToken);
        var map = items.ToDictionary(x => x.SourcePath, StringComparer.OrdinalIgnoreCase);
        cache.Set(CacheKey, map, TimeSpan.FromMinutes(1));
        return map;
    }

    public void Invalidate() => cache.Remove(CacheKey);
}
