using System.Text.RegularExpressions;

namespace BolNews.Web.Services.Video;

public enum YoutubeSourceKind { Invalid, Video, Playlist, Channel }

/// <summary>What a pasted YouTube link points at. <see cref="Error"/> explains an unusable link in plain words.</summary>
public sealed record YoutubeRef(YoutubeSourceKind Kind, string Id, bool IsShort, string? Error = null)
{
    public bool IsValid => Kind != YoutubeSourceKind.Invalid;
}

public static class YoutubeUrl
{
    private static readonly Regex VideoId = new("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);
    private static readonly Regex PlaylistId = new("^(PL|UU|FL|OL|LL)[A-Za-z0-9_-]{10,}$", RegexOptions.Compiled);
    private static readonly Regex ChannelId = new("^UC[A-Za-z0-9_-]{22}$", RegexOptions.Compiled);

    private static YoutubeRef Bad(string why) => new(YoutubeSourceKind.Invalid, string.Empty, false, why);

    /// <summary>Understands watch, youtu.be, shorts, embed, live, playlist and /channel/ links, or a bare video, playlist or channel id.</summary>
    public static YoutubeRef Parse(string? input, bool markedShort = false)
    {
        var text = (input ?? string.Empty).Trim();
        if (text.Length == 0) return Bad("The link is empty.");

        if (!text.Contains('/') && !text.Contains('.'))
        {
            if (ChannelId.IsMatch(text)) return new(YoutubeSourceKind.Channel, text, markedShort);
            if (PlaylistId.IsMatch(text)) return new(YoutubeSourceKind.Playlist, text, markedShort);
            if (VideoId.IsMatch(text)) return new(YoutubeSourceKind.Video, text, markedShort);
            return Bad("That does not look like a YouTube link or id.");
        }

        if (!text.StartsWith("http", StringComparison.OrdinalIgnoreCase)) text = "https://" + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            return Bad("That is not a valid web address.");

        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.")) host = host[4..];
        if (host.StartsWith("m.")) host = host[2..];
        var query = ParseQuery(uri.Query);
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (host == "youtu.be")
            return segments.Length > 0 && VideoId.IsMatch(segments[0]) ? new(YoutubeSourceKind.Video, segments[0], markedShort) : Bad("The video id in this youtu.be link is not valid.");

        if (host is not ("youtube.com" or "youtube-nocookie.com" or "music.youtube.com"))
            return Bad("Only YouTube links can be used.");

        if (segments.Length >= 2 && segments[0] is "shorts" or "embed" or "live" or "v")
        {
            var id = segments[1];
            return VideoId.IsMatch(id) ? new(YoutubeSourceKind.Video, id, markedShort || segments[0] == "shorts") : Bad("The video id in this link is not valid.");
        }

        if (segments.Length >= 2 && segments[0] == "channel")
            return ChannelId.IsMatch(segments[1]) ? new(YoutubeSourceKind.Channel, segments[1], markedShort) : Bad("The channel id in this link is not valid.");

        if (segments.Length >= 1 && (segments[0].StartsWith('@') || segments[0] is "c" or "user"))
            return Bad("Channel names such as @name cannot be used. Open the channel, copy its channel id (starts with UC) from the About page, and paste youtube.com/channel/UC... instead.");

        if (segments.Length >= 1 && segments[0] == "playlist")
        {
            return query.TryGetValue("list", out var list) && PlaylistId.IsMatch(list)
                ? new(YoutubeSourceKind.Playlist, list, markedShort)
                : Bad("The playlist id in this link is not valid.");
        }

        if (segments.Length >= 1 && segments[0] == "watch")
        {
            if (query.TryGetValue("v", out var v) && VideoId.IsMatch(v)) return new(YoutubeSourceKind.Video, v, markedShort);
            return Bad("The video id in this link is not valid.");
        }

        return Bad("This YouTube link is not a video, Short, playlist or channel link.");
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var i = pair.IndexOf('=');
            if (i <= 0) continue;
            result[Uri.UnescapeDataString(pair[..i])] = Uri.UnescapeDataString(pair[(i + 1)..].Replace('+', ' '));
        }
        return result;
    }
}
