using System.Xml;
using System.Xml.Linq;

namespace BolNews.Web.Services.Video;

/// <summary>One video as shown on a carousel card.</summary>
public sealed record VideoCard(string VideoId, string Title, DateTime? PublishedAt, bool IsShort, string? MediaUrl = null, string? PosterUrl = null)
{
    /// <summary>True for a video from the media library (played with the browser's own video player).</summary>
    public bool IsMedia => MediaUrl is not null;
    public string? ThumbnailUrl => IsMedia ? PosterUrl : $"https://i.ytimg.com/vi/{VideoId}/hqdefault.jpg";
    /// <summary>The value that replaces {id} in the details link. Media videos use "m.123" so they cannot clash with a YouTube id.</summary>
    public string DetailsKey => IsMedia ? "m." + VideoId : VideoId;
}

/// <summary>Reads YouTube's public Atom feeds (playlists and channels) and oEmbed answers. Needs no API key.</summary>
public static class YoutubeFeedParser
{
    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
    private static readonly XNamespace Yt = "http://www.youtube.com/xml/schemas/2015";

    public static List<VideoCard> ParseFeed(string xml, bool isShort)
    {
        var cards = new List<VideoCard>();
        if (string.IsNullOrWhiteSpace(xml)) return cards;
        XDocument doc;
        try
        {
            using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4_000_000 });
            doc = XDocument.Load(reader);
        }
        catch (XmlException) { return cards; }

        foreach (var entry in doc.Descendants(Atom + "entry"))
        {
            var id = entry.Element(Yt + "videoId")?.Value?.Trim();
            var title = entry.Element(Atom + "title")?.Value?.Trim();
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(title)) continue;
            DateTime? published = DateTime.TryParse(entry.Element(Atom + "published")?.Value, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var p) ? p : null;
            cards.Add(new VideoCard(id, title, published, isShort));
        }
        return cards;
    }

    /// <summary>The title from a YouTube oEmbed answer, or null when it cannot be read.</summary>
    public static string? ParseOEmbedTitle(string json)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("title", out var t) ? t.GetString() : null;
        }
        catch (System.Text.Json.JsonException) { return null; }
    }

    /// <summary>The feed address for a playlist or channel. A channel marked as Shorts uses its Shorts-only playlist.</summary>
    public static string? FeedUrl(YoutubeRef source) => source.Kind switch
    {
        YoutubeSourceKind.Playlist => $"https://www.youtube.com/feeds/videos.xml?playlist_id={source.Id}",
        YoutubeSourceKind.Channel when source.IsShort => $"https://www.youtube.com/feeds/videos.xml?playlist_id=UUSH{source.Id[2..]}",
        YoutubeSourceKind.Channel => $"https://www.youtube.com/feeds/videos.xml?channel_id={source.Id}",
        _ => null
    };
}
