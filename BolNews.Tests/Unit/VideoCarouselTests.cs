using BolNews.Domain.Entities;
using BolNews.Web.Services.Video;
using FluentAssertions;
using Xunit;

namespace BolNews.Tests.Unit;

public class VideoCarouselTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=PLabcdefghijkl", YoutubeSourceKind.Video, "dQw4w9WgXcQ", false)]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?t=3", YoutubeSourceKind.Video, "dQw4w9WgXcQ", false)]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ", YoutubeSourceKind.Video, "dQw4w9WgXcQ", true)]
    [InlineData("https://www.youtube.com/playlist?list=PLabcdefghijklmnop", YoutubeSourceKind.Playlist, "PLabcdefghijklmnop", false)]
    [InlineData("https://www.youtube.com/channel/UCabcdefghijklmnopqrstuv", YoutubeSourceKind.Channel, "UCabcdefghijklmnopqrstuv", false)]
    [InlineData("https://www.youtube.com/@somechannel", YoutubeSourceKind.Invalid, "", false)]
    [InlineData("https://example.com/watch?v=dQw4w9WgXcQ", YoutubeSourceKind.Invalid, "", false)]
    public void Parse_recognises_links(string url, YoutubeSourceKind kind, string id, bool isShort)
    {
        var r = YoutubeUrl.Parse(url);
        r.Kind.Should().Be(kind);
        r.Id.Should().Be(id);
        r.IsShort.Should().Be(isShort);
    }

    [Fact]
    public void ParseFeed_reads_entries()
    {
        const string xml = "<feed xmlns:yt='http://www.youtube.com/xml/schemas/2015' xmlns='http://www.w3.org/2005/Atom'><entry><yt:videoId>dQw4w9WgXcQ</yt:videoId><title>Hello &amp; welcome</title><published>2026-12-01T10:00:00+00:00</published></entry></feed>";
        var cards = YoutubeFeedParser.ParseFeed(xml, false);
        cards.Should().ContainSingle().Which.Title.Should().Be("Hello & welcome");
    }

    [Fact]
    public void Normalize_clamps_and_rejects_unsafe_details_links()
    {
        var s = VideoCarouselSettings.Normalize(new VideoCarouselSettings { CardCount = 99, PreviewSeconds = 1, DetailsUrlPattern = "//evil.example", Sources = { new VideoSource { Url = " a " }, new VideoSource { Url = "" } } });
        s.CardCount.Should().Be(20);
        s.PreviewSeconds.Should().Be(3);
        s.DetailsUrlPattern.Should().BeEmpty();
        s.Sources.Should().ContainSingle();
    }

    [Fact]
    public void Normalize_keeps_order_and_mixes_media_and_youtube_rows()
    {
        var s = VideoCarouselSettings.Normalize(new VideoCarouselSettings
        {
            Sources =
            {
                new VideoSource { Url = " https://youtu.be/dQw4w9WgXcQ ", Limit = 99 },
                new VideoSource { MediaAssetId = 7, Url = "ignored", Label = " My clip " },
                new VideoSource { Url = "" },
                new VideoSource { MediaAssetId = 0, Url = "" }
            }
        });
        s.Sources.Should().HaveCount(2);
        s.Sources[0].Limit.Should().Be(20);
        s.Sources[1].IsMedia.Should().BeTrue();
        s.Sources[1].Url.Should().BeNull();
        s.Sources[1].Label.Should().Be("My clip");
    }

    [Fact]
    public void Card_details_key_separates_media_from_youtube()
    {
        new VideoCard("dQw4w9WgXcQ", "t", null, false).DetailsKey.Should().Be("dQw4w9WgXcQ");
        new VideoCard("12", "t", null, false, "/uploads/media/a.mp4", null).DetailsKey.Should().Be("m.12");
    }
}
