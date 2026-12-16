using System.Text.Json;

namespace BolNews.Domain.Entities;

/// <summary>
/// One entry in the carousel, in the publisher's order: either a YouTube link (playlist, channel, single video or Short)
/// or one video from the media library (<see cref="MediaAssetId"/>).
/// </summary>
public class VideoSource
{
    // Nullable on purpose: a blank row posts an empty string, which MVC would otherwise reject as "required" and block the whole save.
    public string? Url { get; set; }
    /// <summary>The videos from this YouTube link are Shorts (they get a Shorts badge; cards are the same size as every other card).</summary>
    public bool IsShort { get; set; }
    /// <summary>A video from the media library. When set, <see cref="Url"/> is ignored.</summary>
    public int? MediaAssetId { get; set; }
    /// <summary>Most videos to take from this YouTube link (a long playlist would otherwise fill every card). 0 means no limit.</summary>
    public int? Limit { get; set; }
    /// <summary>Display name of a media library video, kept only so the admin list can show it.</summary>
    public string? Label { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsMedia => MediaAssetId is > 0;
}

/// <summary>
/// Publisher choices for the reusable video carousel: which YouTube links feed it, how many cards it shows, whether cards
/// preview on hover and where a card leads. The component itself can be placed on any page.
/// </summary>
public class VideoCarouselSettings
{
    public const int MaxSources = 20;

    public bool Enabled { get; set; }
    /// <summary>Temporary placement while the final placements are decided: show the carousel under the home page hero.</summary>
    public bool ShowOnHomePage { get; set; }
    public string? Heading { get; set; } = "Videos";
    public int CardCount { get; set; } = 8;
    public bool PreviewOnHover { get; set; } = true;
    public int PreviewSeconds { get; set; } = 10;
    /// <summary>
    /// Where a card leads. "{id}" is replaced by the YouTube video id, for example "/videos/{id}". Empty means the card opens the
    /// video on YouTube in a new tab until the details page exists.
    /// </summary>
    public string? DetailsUrlPattern { get; set; }
    public List<VideoSource> Sources { get; set; } = new();

    public string ToJson() => JsonSerializer.Serialize(Normalize(this));

    public static VideoCarouselSettings FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new VideoCarouselSettings();
        try { return Normalize(JsonSerializer.Deserialize<VideoCarouselSettings>(json)); }
        catch (JsonException) { return new VideoCarouselSettings(); }
    }

    public static bool IsValidDetailsPattern(string? pattern) =>
        string.IsNullOrWhiteSpace(pattern) ||
        ((pattern.StartsWith('/') && !pattern.StartsWith("//", StringComparison.Ordinal)) || pattern.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

    private static string? Trim(string? value, int max)
    {
        var t = (value ?? string.Empty).Trim();
        if (t.Length == 0) return null;
        return t.Length > max ? t[..max] : t;
    }

    public static VideoCarouselSettings Normalize(VideoCarouselSettings? value)
    {
        var s = value ?? new VideoCarouselSettings();
        s.Heading = (s.Heading ?? string.Empty).Trim();
        if (s.Heading.Length > 60) s.Heading = s.Heading[..60];
        s.CardCount = Math.Clamp(s.CardCount, 1, 20);
        s.PreviewSeconds = Math.Clamp(s.PreviewSeconds, 3, 30);
        var pattern = (s.DetailsUrlPattern ?? string.Empty).Trim();
        s.DetailsUrlPattern = IsValidDetailsPattern(pattern) ? pattern : string.Empty;
        s.Sources = (s.Sources ?? new())
            .Where(x => x is not null && (x.MediaAssetId is > 0 || !string.IsNullOrWhiteSpace(x.Url)))
            .Select(x => x.MediaAssetId is > 0
                ? new VideoSource { MediaAssetId = x.MediaAssetId, Label = Trim(x.Label, 120) }
                : new VideoSource { Url = x.Url!.Trim(), IsShort = x.IsShort, Limit = Math.Clamp(x.Limit ?? 0, 0, 20) })
            .Take(MaxSources)
            .ToList();
        return s;
    }
}
