using BolNews.Application.Interfaces;
using BolNews.Domain.Entities;
using BolNews.Domain.Enums;
using BolNews.Web.Services;
using BolNews.Web.Services.Video;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace BolNews.Web.ViewComponents;

public sealed class VideoCarouselVM
{
    public required VideoCarouselSettings Settings { get; init; }
    public required string Heading { get; init; }
    public required IReadOnlyList<VideoCard> Cards { get; init; }
}

/// <summary>
/// Reusable video carousel. Place it on any page with
/// <c>@await Component.InvokeAsync("VideoCarousel")</c>; optional count and heading override the publisher's defaults.
/// Cards follow the publisher's order of YouTube links and media library videos. Renders nothing when the carousel is
/// disabled or no videos could be loaded.
/// </summary>
public sealed class VideoCarouselViewComponent(
    SiteProfileService profiles, YoutubeVideoService youtube, IMediaLibraryService media, IMemoryCache cache) : ViewComponent
{
    private sealed record MediaHit(VideoCard? Card);

    public async Task<IViewComponentResult> InvokeAsync(int? count = null, string? heading = null)
    {
        var ct = HttpContext.RequestAborted;
        var profile = await profiles.GetAsync(ct);
        var settings = profile.Video;
        if (!settings.Enabled || settings.Sources.Count == 0) return Content(string.Empty);

        var take = Math.Clamp(count ?? settings.CardCount, 1, 20);

        // Start every YouTube link at once; each is cached on its own.
        var pending = settings.Sources.Select(s => s.IsMedia ? null : youtube.GetSourceCardsAsync(s, ct)).ToList();

        var cards = new List<VideoCard>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < settings.Sources.Count && cards.Count < take; i++)
        {
            var source = settings.Sources[i];
            IEnumerable<VideoCard> found;
            if (source.IsMedia)
            {
                var card = await GetMediaCardAsync(source.MediaAssetId!.Value);
                found = card is null ? Array.Empty<VideoCard>() : new[] { card };
            }
            else
            {
                found = await pending[i]!;
                if (source.Limit is > 0) found = found.Take(source.Limit.Value);
            }
            foreach (var card in found)
            {
                if (cards.Count >= take) break;
                if (seen.Add(card.DetailsKey)) cards.Add(card);
            }
        }
        if (cards.Count == 0) return Content(string.Empty);

        var title = string.IsNullOrWhiteSpace(heading) ? (settings.Heading ?? string.Empty) : heading.Trim();
        return View(new VideoCarouselVM { Settings = settings, Heading = title, Cards = cards });
    }

    private async Task<VideoCard?> GetMediaCardAsync(int id)
    {
        var key = "vc-media:" + id;
        if (cache.TryGetValue(key, out MediaHit? hit) && hit is not null) return hit.Card;

        VideoCard? card = null;
        var asset = await media.GetByIdAsync(id);
        if (asset is { MediaType: MediaType.Video } && !string.IsNullOrWhiteSpace(asset.Url) && asset.Url.StartsWith('/'))
        {
            var title = FirstNonBlank(asset.Caption, asset.AltText, Path.GetFileNameWithoutExtension(asset.OriginalFileName)) ?? "Video";
            card = new VideoCard(id.ToString(), title, asset.CreatedAt, false, asset.Url, string.IsNullOrWhiteSpace(asset.ThumbnailUrl) ? null : asset.ThumbnailUrl);
        }
        cache.Set(key, new MediaHit(card), TimeSpan.FromMinutes(5));
        return card;
    }

    private static string? FirstNonBlank(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();
}
