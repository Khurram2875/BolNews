using BolNews.Domain.Entities;
using BolNews.Web.Services;
using BolNews.Web.Services.Video;
using Microsoft.AspNetCore.Mvc;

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
/// Renders nothing when the carousel is disabled or no videos could be loaded.
/// </summary>
public sealed class VideoCarouselViewComponent(SiteProfileService profiles, YoutubeVideoService videos) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int? count = null, string? heading = null)
    {
        var profile = await profiles.GetAsync(HttpContext.RequestAborted);
        var settings = profile.Video;
        if (!settings.Enabled || settings.Sources.Count == 0) return Content(string.Empty);

        var take = Math.Clamp(count ?? settings.CardCount, 1, 20);
        var cards = await videos.GetCardsAsync(settings, take, HttpContext.RequestAborted);
        if (cards.Count == 0) return Content(string.Empty);

        var title = string.IsNullOrWhiteSpace(heading) ? (settings.Heading ?? string.Empty) : heading.Trim();
        return View(new VideoCarouselVM { Settings = settings, Heading = title, Cards = cards });
    }
}
