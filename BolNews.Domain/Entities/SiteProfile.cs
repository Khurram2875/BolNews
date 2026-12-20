namespace BolNews.Domain.Entities;

using BolNews.Domain.Enums;

/// <summary>
/// Per-installation newsroom identity and public-facing customization.
/// Each commercial customer deployment owns its own database/profile.
/// </summary>
public class SiteProfile
{
    public int Id { get; set; }
    /// <summary>Article review and direct-publishing policy selected by the publisher.</summary>
    public EditorialWorkflowMode EditorialWorkflowMode { get; set; } = EditorialWorkflowMode.AuthorAndSubEditorDirect;
    public string SiteName { get; set; } = "Newsroom";
    public string ShortName { get; set; } = "Newsroom";
    public string Tagline { get; set; } = "Latest news and updates";
    public string HeaderLogoUrl { get; set; } = "/images/brand-placeholder.svg";
    public string FooterLogoUrl { get; set; } = "/images/brand-placeholder.svg";
    public string FaviconUrl { get; set; } = "/images/brand-placeholder.svg";
    public string PrimaryColor { get; set; } = "#245a75";
    public string AccentColor { get; set; } = "#d47b35";
    public string ThemeName { get; set; } = "default";
    public string FontFamily { get; set; } = "Inter";
    /// <summary>Public site language: "en" (left-to-right) or "ur" (Urdu, right-to-left).</summary>
    public string LanguageCode { get; set; } = "en";
    /// <summary>Root font size in px for the public site (rem-based text scales with it). Default 16.</summary>
    public int BaseFontSizePx { get; set; } = 16;
    /// <summary>Article body text size in px; 0 keeps the theme default.</summary>
    public int ArticleFontSizePx { get; set; }
    /// <summary>Comma-separated ordered category IDs for the public navigation. Null uses the legacy default.</summary>
    public string? NavigationCategoryIds { get; set; }
    /// <summary>Extra menu links shown after the categories, one per line as "Label|/path" or "Label|https://url". Empty shows none.</summary>
    public string? NavigationExtraLinks { get; set; }
    public string LiveStreamUrl { get; set; } = "/live";
    public string? LiveVideoEmbedUrl { get; set; }
    public string? LiveThumbnailUrl { get; set; }
    public string CopyrightText { get; set; } = "All rights reserved.";
    public string DefaultMetaTitle { get; set; } = "Newsroom | Latest News";
    public string DefaultMetaDescription { get; set; } = "Latest news and updates.";
    public string? CustomCss { get; set; }
    /// <summary>JSON of <see cref="StyleSettings"/> (typography/colour controls). Null = theme defaults.</summary>
    public string? StyleSettingsJson { get; set; }

    private StyleSettings? _style;
    /// <summary>Parsed view of <see cref="StyleSettingsJson"/> used by the admin form; not stored as a column.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public StyleSettings Style
    {
        get => _style ??= StyleSettings.FromJson(StyleSettingsJson);
        set => _style = value ?? new StyleSettings();
    }
    public string? CustomBlocksJson { get; set; }

    private CustomBlocks? _blocks;
    /// <summary>Parsed view of <see cref="CustomBlocksJson"/>; not stored as a column.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public CustomBlocks Blocks
    {
        get => _blocks ??= CustomBlocks.FromJson(CustomBlocksJson);
        set => _blocks = value ?? new CustomBlocks();
    }
    public string? HomeLayoutJson { get; set; }

    private HomeLayoutSettings? _homeLayout;
    /// <summary>Parsed view of <see cref="HomeLayoutJson"/>; not stored as a column.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public HomeLayoutSettings HomeLayout
    {
        get => _homeLayout ??= HomeLayoutSettings.FromJson(HomeLayoutJson);
        set => _homeLayout = value ?? new HomeLayoutSettings();
    }
    /// <summary>Server text-to-speech settings (JSON; the API key inside is encrypted).</summary>
    public string? TtsSettingsJson { get; set; }

    private TtsSettings? _tts;
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public TtsSettings Tts
    {
        get => _tts ??= TtsSettings.FromJson(TtsSettingsJson);
        set => _tts = value ?? new TtsSettings();
    }
    /// <summary>Outgoing email (SMTP) settings as JSON; the password inside is encrypted.</summary>
    public string? EmailSettingsJson { get; set; }

    private EmailSettings? _email;
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public EmailSettings Email
    {
        get => _email ??= EmailSettings.FromJson(EmailSettingsJson);
        // Setters never normalise: tidying lists while MVC is binding drops posted rows and leaves the form invalid with a blank error.
        // Normalize() runs explicitly on save and preview.
        set => _email = value ?? new EmailSettings();
    }
    /// <summary>Video carousel settings as JSON (YouTube sources, card count, hover preview).</summary>
    public string? VideoSettingsJson { get; set; }

    private VideoCarouselSettings? _video;
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public VideoCarouselSettings Video
    {
        get => _video ??= VideoCarouselSettings.FromJson(VideoSettingsJson);
        // Not normalised here: cleaning the list during model binding drops posted rows and leaves the form flagged invalid.
        // Normalize() is applied explicitly on save and preview.
        set => _video = value ?? new VideoCarouselSettings();
    }
    public string? AdScriptUrl { get; set; }
    public string? WhatsAppUrl { get; set; }
    public string? FacebookUrl { get; set; }
    public string? XUrl { get; set; }
    public string? YouTubeUrl { get; set; }
    public string? InstagramUrl { get; set; }
    public string? TikTokUrl { get; set; }
    public string? UrduEditionUrl { get; set; }
    public string OtherEditionLabel { get; set; } = "Urdu";
    public string? FooterColumnOneLinks { get; set; } = "Latest News|/category/latest-news\nHealth|/category/health\nShowbiz|/category/showbiz\nTrending|/category/trending\nViral|/category/viral";
    public string? FooterColumnTwoLinks { get; set; } = "About Us|/about-us\nContact Us|/contact-us\nAdvertise With Us|/advertise\nLive|/live";
    public string? FooterColumnThreeLinks { get; set; } = "Branded Content|/branded-content\nPrivacy Policy|/privacy-policy\nTerms Of Service|/terms-of-service\nEditorial Policy|/editorial-policy\nBlog|/blogs";
    public string? AboutContent { get; set; }
    public string? ContactContent { get; set; }
    public string? AdvertiseContent { get; set; }
    public string? BlogsContent { get; set; }
    public string? BrandedContent { get; set; }
    public string? EditorialPolicyContent { get; set; }
    public string? PrivacyPolicyContent { get; set; }
    public string? TermsOfServiceContent { get; set; }
    public DateTime UpdatedAt { get; set; }
}
