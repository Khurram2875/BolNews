using BolNews.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace BolNews.Web.Services.Video;

/// <summary>Collects the cards for the video carousel from the publisher's YouTube links, cached so pages never wait on YouTube.</summary>
public sealed class YoutubeVideoService(IHttpClientFactory httpFactory, IMemoryCache cache, ILogger<YoutubeVideoService> logger)
{
    public const string HttpClientName = "youtube-feeds";
    private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan Failed = TimeSpan.FromMinutes(5);

    /// <summary>The videos behind one YouTube link, cached per link so a slow or failing link never holds up the others.</summary>
    public async Task<IReadOnlyList<VideoCard>> GetSourceCardsAsync(VideoSource source, CancellationToken ct = default)
    {
        var key = "yt-source:" + (source.IsShort ? "s:" : "v:") + source.Url;
        if (cache.TryGetValue(key, out IReadOnlyList<VideoCard>? hit) && hit is not null) return hit;
        var cards = await LoadSourceAsync(source, ct);
        cache.Set(key, (IReadOnlyList<VideoCard>)cards, cards.Count > 0 ? Fresh : Failed);
        return cards;
    }

    private async Task<List<VideoCard>> LoadSourceAsync(VideoSource source, CancellationToken ct)
    {
        var reference = YoutubeUrl.Parse(source.Url, source.IsShort);
        if (!reference.IsValid) { logger.LogWarning("Video source ignored ({Url}): {Reason}", source.Url, reference.Error); return new(); }
        try
        {
            var http = httpFactory.CreateClient(HttpClientName);
            if (reference.Kind == YoutubeSourceKind.Video)
            {
                var watch = Uri.EscapeDataString($"https://www.youtube.com/watch?v={reference.Id}");
                var json = await http.GetStringAsync($"https://www.youtube.com/oembed?url={watch}&format=json", ct);
                var title = YoutubeFeedParser.ParseOEmbedTitle(json);
                return string.IsNullOrWhiteSpace(title) ? new() : new() { new VideoCard(reference.Id, title, null, reference.IsShort) };
            }
            var feedUrl = YoutubeFeedParser.FeedUrl(reference)!;
            var xml = await http.GetStringAsync(feedUrl, ct);
            return YoutubeFeedParser.ParseFeed(xml, reference.IsShort);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Could not load YouTube videos for {Url}", source.Url);
            return new();
        }
    }
}
