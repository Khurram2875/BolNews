using System.Text.RegularExpressions;
using BolNews.Domain.Entities;

namespace BolNews.Web.Services;

public static class PublisherThemeCatalog
{
    private static readonly IReadOnlyDictionary<string, string> FontStacks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Inter"] = "'Inter', Arial, sans-serif",
        ["Poppins"] = "'Poppins', Arial, sans-serif",
        ["Roboto"] = "'Roboto', Arial, sans-serif",
        ["Open Sans"] = "'Open Sans', Arial, sans-serif",
        ["Lato"] = "'Lato', Arial, sans-serif",
        ["Merriweather"] = "'Merriweather', Georgia, serif",
        ["Playfair Display"] = "'Playfair Display', Georgia, serif",
        ["Source Sans 3"] = "'Source Sans 3', Arial, sans-serif",
        ["System UI"] = "system-ui, -apple-system, 'Segoe UI', sans-serif",
        ["Georgia"] = "Georgia, 'Times New Roman', serif",
        ["Arial"] = "Arial, Helvetica, sans-serif",
        ["Noto Nastaliq Urdu"] = "'Noto Nastaliq Urdu', 'Noto Naskh Arabic', serif",
        ["Noto Naskh Arabic"] = "'Noto Naskh Arabic', 'Noto Nastaliq Urdu', serif",
        ["Gulzar"] = "'Gulzar', 'Noto Nastaliq Urdu', serif",
        ["Lateef"] = "'Lateef', 'Noto Naskh Arabic', serif",
        ["Scheherazade New"] = "'Scheherazade New', 'Noto Naskh Arabic', serif",
        ["Amiri"] = "'Amiri', 'Noto Naskh Arabic', serif",
        ["Jameel Noori Nastaleeq"] = "'Jameel Noori Nastaleeq', 'Noto Nastaliq Urdu', 'Noto Naskh Arabic', serif",
        ["Alvi Nastaleeq"] = "'Alvi Nastaleeq', 'Noto Nastaliq Urdu', 'Noto Naskh Arabic', serif",
        ["Nafees Web Naskh"] = "'Nafees Web Naskh', 'Noto Naskh Arabic', 'Noto Nastaliq Urdu', serif",
        ["Nafees Naskh"] = "'Nafees Naskh', 'Noto Naskh Arabic', 'Noto Nastaliq Urdu', serif",
        ["Al Qalam Fakhar Naveed"] = "'Al Qalam Fakhar Naveed', 'Noto Naskh Arabic', 'Noto Nastaliq Urdu', serif",
        ["Haider"] = "'Haider', 'Noto Naskh Arabic', 'Noto Nastaliq Urdu', serif",
        ["Shamsheer Unicode"] = "'Shamsheer Unicode', 'Noto Naskh Arabic', 'Noto Nastaliq Urdu', serif"
    };

    /// <summary>
    /// Fonts served from this site (wwwroot/fonts) instead of Google Fonts: family name -> (file, css format).
    /// A local font only appears in the Publisher Settings list when its file is actually present.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, (string File, string Format)[]> LocalFonts =
        new Dictionary<string, (string, string)[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Jameel Noori Nastaleeq"] = new[] { ("JameelNooriNastaleeq.woff2", "woff2") },
            ["Alvi Nastaleeq"] = new[] { ("AlviNastaleeq.ttf", "truetype") },
            // First file that exists wins, so either a .woff2 or the original .ttf can be dropped in.
            ["Nafees Web Naskh"] = new[] { ("NafeesWebNaskh.woff2", "woff2"), ("NafeesWebNaskh.ttf", "truetype") },
            ["Nafees Naskh"] = new[] { ("NafeesNaskh.woff2", "woff2"), ("NafeesNaskh.ttf", "truetype") },
            ["Al Qalam Fakhar Naveed"] = new[] { ("AlQalamFakharNaveed.woff2", "woff2"), ("AlQalamFakharNaveed.ttf", "truetype") },
            ["Haider"] = new[] { ("Haider.woff2", "woff2"), ("Haider.ttf", "truetype") },
            ["Shamsheer Unicode"] = new[] { ("ShamsheerUnicode.woff2", "woff2"), ("ShamsheerUnicode.ttf", "truetype") }
        };

    private static (string File, string Format)? FindLocalFile(string name)
    {
        if (_webRoot != null && LocalFonts.TryGetValue(name, out var options))
            return options.Select(o => ((string File, string Format)?)o).FirstOrDefault(o => File.Exists(Path.Combine(_webRoot, "fonts", o!.Value.File)));
        return Discovered().TryGetValue(name, out var d) ? d : null;
    }

    private static string? _webRoot;

    // ---- Fonts dropped into wwwroot/fonts are discovered automatically: "My Font.ttf" appears as "My Font".
    private static readonly object ScanLock = new();
    private static DateTime _scannedAt = DateTime.MinValue;
    private static Dictionary<string, (string File, string Format)> _discovered = new(StringComparer.OrdinalIgnoreCase);
    private static readonly (string Ext, string Format)[] FontExtensions =
        { (".woff2", "woff2"), (".woff", "woff"), (".ttf", "truetype"), (".otf", "opentype") };

    private static IReadOnlyDictionary<string, (string File, string Format)> Discovered()
    {
        if (_webRoot == null) return _discovered;
        lock (ScanLock)
        {
            if (DateTime.UtcNow - _scannedAt < TimeSpan.FromSeconds(20)) return _discovered;
            var found = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
            var dir = Path.Combine(_webRoot, "fonts");
            if (Directory.Exists(dir))
            {
                foreach (var (ext, format) in FontExtensions) // earlier extensions win (woff2 before ttf)
                {
                    foreach (var path in Directory.EnumerateFiles(dir, "*" + ext))
                    {
                        var file = Path.GetFileName(path);
                        var name = Regex.Replace(Path.GetFileNameWithoutExtension(file).Replace('_', ' ').Replace('-', ' '), @"\s+", " ").Trim();
                        // Only plain names are accepted: the name is written into CSS.
                        if (name.Length == 0 || name.Length > 60 || !Regex.IsMatch(name, @"^[\p{L}\p{N} .()]+$")) continue;
                        if (FontStacks.ContainsKey(name) || LocalFonts.ContainsKey(name)) continue;
                        found.TryAdd(name, (file, format));
                    }
                }
            }
            _discovered = found;
            _scannedAt = DateTime.UtcNow;
            return _discovered;
        }
    }

    private static string StackFor(string name) =>
        FontStacks.TryGetValue(name, out var stack)
            ? stack
            : $"'{name}', 'Noto Naskh Arabic', 'Noto Nastaliq Urdu', system-ui, -apple-system, 'Segoe UI', Roboto, Arial, sans-serif";

    private static bool IsUrduFont(string name) =>
        UrduFonts.Contains(name, StringComparer.OrdinalIgnoreCase) || Discovered().ContainsKey(name);

    /// <summary>Call once at startup so local fonts can be checked on disk.</summary>
    public static void ConfigureWebRoot(string? webRootPath) => _webRoot = webRootPath;

    private static bool IsAvailable(string name) =>
        !LocalFonts.ContainsKey(name) || FindLocalFile(name) != null;

    public static IReadOnlyCollection<string> Languages { get; } = new[] { "en", "ur" };
    private static readonly string[] UrduFonts =
    {
        "Noto Nastaliq Urdu", "Noto Naskh Arabic", "Gulzar", "Lateef", "Scheherazade New", "Amiri",
        "Jameel Noori Nastaleeq", "Alvi Nastaleeq", "Nafees Web Naskh", "Nafees Naskh",
        "Al Qalam Fakhar Naveed", "Haider", "Shamsheer Unicode"
    };

    public static string NormalizeLanguage(string? value) =>
        Languages.FirstOrDefault(code => string.Equals(code, value, StringComparison.OrdinalIgnoreCase)) ?? "en";

    /// <summary>Urdu (and other right-to-left languages) render right-to-left.</summary>
    public static bool IsRtl(string? languageCode) => NormalizeLanguage(languageCode) == "ur";

    public static string TextDirection(string? languageCode) => IsRtl(languageCode) ? "rtl" : "ltr";

    private static readonly string[] GoogleFonts =
    {
        "Inter", "Poppins", "Roboto", "Open Sans", "Lato", "Merriweather", "Playfair Display", "Source Sans 3",
        "Noto Nastaliq Urdu", "Noto Naskh Arabic", "Gulzar", "Lateef", "Scheherazade New", "Amiri"
    };

    public static IReadOnlyCollection<string> FontNames =>
        FontStacks.Keys.Where(IsAvailable).Concat(Discovered().Keys).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name).ToArray();
    public static IReadOnlyCollection<string> ThemeNames { get; } = new[] { "default", "dark", "editorial", "bold" };

    public static string NormalizeTheme(string? value) =>
        ThemeNames.FirstOrDefault(name => string.Equals(name, value, StringComparison.OrdinalIgnoreCase)) ?? "default";

    public static string NormalizeFont(string? value) =>
        FontNames.FirstOrDefault(name => string.Equals(name, value, StringComparison.OrdinalIgnoreCase)) ?? "Inter";

    public static string GetGoogleFontStylesheetUrl(string? fontName)
    {
        var font = NormalizeFont(fontName);
        if (!GoogleFonts.Contains(font, StringComparer.OrdinalIgnoreCase)) return string.Empty;
        var family = Uri.EscapeDataString(font).Replace("%20", "+", StringComparison.Ordinal);
        // Urdu faces ship fewer weights; asking Google for a missing weight makes the whole request fail.
        var weights = font switch
        {
            "Noto Nastaliq Urdu" or "Noto Naskh Arabic" => "400;500;600;700",
            "Gulzar" => "400",
            "Lateef" => "400;700",
            "Scheherazade New" or "Amiri" => "400;700",
            _ => "400;500;600;700;800"
        };
        return $"https://fonts.googleapis.com/css2?family={family}:wght@{weights}&display=swap";
    }

    /// <summary>
    /// Stylesheet URL for the font the page actually renders with. On an Urdu site whose selected font has no
    /// Urdu glyphs (for example Inter) the Urdu font is used instead so text never falls back to a system font.
    /// </summary>
    public static string GetEffectiveFont(SiteProfile profile)
    {
        var font = NormalizeFont(profile.FontFamily);
        return IsRtl(profile.LanguageCode) && !IsUrduFont(font)
            ? "Noto Nastaliq Urdu"
            : font;
    }

    /// <summary>The selected font when it covers Urdu, otherwise Noto Nastaliq Urdu. Used for Urdu text in the admin editors.</summary>
    private static string GetUrduFont(SiteProfile profile)
    {
        var font = NormalizeFont(profile.FontFamily);
        return IsUrduFont(font) ? font : "Noto Nastaliq Urdu";
    }

    private const string ArabicScriptRange = "U+0600-06FF,U+0750-077F,U+08A0-08FF,U+FB50-FDFF,U+FE70-FEFF,U+200C-200F,U+2010-2011,U+25CC";

    private static string BuildFontFaceCss(string fontName)
    {
        var local = FindLocalFile(fontName);
        if (local == null) return string.Empty;
        // Urdu fonts are limited to Arabic-script characters. Many of them have an empty or zero-width space and no real
        // Latin letters, which made English text (admin labels, numbers) run together. Spaces, Latin letters and
        // digits now come from the fallback fonts in the stack instead.
        // These local files hold a single (regular) weight. Declaring it honestly as 400 lets the browser draw bold itself
        // when a heavier weight is chosen; declaring a 100-900 range told it the font was variable, so it never did.
        var range = IsUrduFont(fontName) ? $"unicode-range:{ArabicScriptRange};" : "";
        return $"@font-face{{font-family:'{fontName}';src:url('/fonts/{local.Value.File}') format('{local.Value.Format}');font-weight:400;font-style:normal;font-display:swap;{range}}}";
    }

    public static string BuildCssVariables(SiteProfile profile, bool publicSite = true)
    {
        var theme = NormalizeTheme(profile.ThemeName);
        var font = StackFor(publicSite ? GetEffectiveFont(profile) : NormalizeFont(profile.FontFamily));
        var primary = SafeColor(profile.PrimaryColor, "#d30b12");
        var accent = SafeColor(profile.AccentColor, primary);
        var (background, surface, surfaceAlt, border, text, bodyText, muted, navBackground, navText) = theme switch
        {
            "dark" => ("#0d0d0d", "#1a1a1a", "#141414", "#2a2a2a", "#f0f0f0", "#c8c8c8", "#a0a0a0", "#0a0a0a", "rgba(240,240,240,.82)"),
            "editorial" => ("#fdf6e3", "#fffef8", "#f5eed6", "#e8dfc2", "#1a1008", "#2e2416", "#8a7a5a", "#1a1008", ""),
            "bold" => ("#f0f0f0", "#ffffff", "#e4e4e4", "#d0d0d0", "#0a0a0a", "#1a1a1a", "#666666", primary, "#ffffff"),
            _ => ("#f5f4f0", "#ffffff", "#f0ede6", "#e0dbd0", "#111111", "#2d2d2d", "#767676", "#111111", "rgba(255,255,255,.82)")
        };
        if (theme == "editorial") navText = "rgba(253,246,227,.82)";
        // The main menu bar keeps the classic BOL look under the default theme: white bar, brand-coloured links, brand-coloured
        // hover. (--bn-nav-bg stays dark because the footer, page banners and sign-in screens use it.) Other themes use their nav colours.
        var classicMenu = theme == "default";
        var menuBg = classicMenu ? "#ffffff" : navBackground;
        var menuText = classicMenu ? primary : navText;
        var menuBorder = classicMenu ? "#cfcfcf" : "var(--bn-border)";
        var baseSize = Math.Clamp(profile.BaseFontSizePx, 12, 24);
        var articleSize = profile.ArticleFontSizePx;
        var sizeCss = (baseSize != 16 ? $"html:root{{font-size:{baseSize}px;}}" : "") +
                      (articleSize >= 12 && articleSize <= 40
                          ? $"html .bn-article-body,html .bn-article-body p,html .bn-article-body li{{font-size:{articleSize}px;}}"
                          : "");
        var urduFont = GetUrduFont(profile);
        var fontFaces = BuildFontFaceCss(urduFont) + BuildFontFaceCss(NormalizeFont(profile.FontFamily));
        var primaryRgb = ToRgb(primary);
        var accentRgb = ToRgb(accent);

        return fontFaces + sizeCss + PublisherStyleCss.Build(profile.Style) + $":root{{--bn-font-urdu:{StackFor(urduFont)};--bn-bg:{background};--bn-surface:{surface};--bn-surface-alt:{surfaceAlt};--bn-border:{border};--bn-text-primary:{text};--bn-text-body:{bodyText};--bn-text-muted:{muted};--bn-brand-primary:{primary};--bn-brand-accent:{accent};--bn-brand-accent-hover:{Darken(accent)};--bn-accent:{primary};--bn-accent-hover:{Darken(primary)};--bn-primary-rgb:{primaryRgb};--bn-accent-rgb:{accentRgb};--bn-on-primary:{ContrastText(primary)};--bn-on-accent:{ContrastText(accent)};--bn-nav-bg:{navBackground};--bn-nav-text:{navText};--bn-nav-text-hover:#ffffff;--bn-nav-active:{primary};--bn-menu-bg:{menuBg};--bn-menu-text:{menuText};--bn-menu-hover-bg:{primary};--bn-menu-hover-text:#ffffff;--bn-menu-border:{menuBorder};--bn-ticker-bg:{accent};--bn-ticker-text:#ffffff;--bn-font-family:{font};--bn-font-body:{font};--bn-font-display:{font};--bn-font-ui:{font};--bn-font-accent:{font};--bs-body-font-family:var(--bn-font-family);--bs-body-bg:var(--bn-bg);--bs-body-color:var(--bn-text-primary);--bs-card-bg:var(--bn-surface);--bs-card-color:var(--bn-text-primary);--bs-border-color:var(--bn-border);--bs-primary-rgb:{primaryRgb};--bs-danger-rgb:{primaryRgb};--bs-link-color-rgb:{accentRgb};--bs-link-hover-color-rgb:{primaryRgb};}}";
    }

    private static string SafeColor(string? value, string fallback) =>
        !string.IsNullOrWhiteSpace(value) && Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$") ? value : fallback;

    /// <summary>Black or white, whichever stays readable on top of the given colour (WCAG relative luminance).</summary>
    private static string ContrastText(string hex)
    {
        double Channel(int index)
        {
            var c = Convert.ToInt32(hex.Substring(index * 2 - 1, 2), 16) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        var luminance = 0.2126 * Channel(1) + 0.7152 * Channel(2) + 0.0722 * Channel(3);
        return luminance > 0.4 ? "#111111" : "#ffffff";
    }

    private static string ToRgb(string hex) => string.Join(",", Enumerable.Range(1, 3)
        .Select(index => Convert.ToInt32(hex.Substring(index * 2 - 1, 2), 16)));

    private static string Darken(string hex)
    {
        var channels = Enumerable.Range(1, 3).Select(index => Convert.ToInt32(hex.Substring(index * 2 - 1, 2), 16) * 0.82)
            .Select(value => ((int)value).ToString("x2"));
        return "#" + string.Concat(channels);
    }
}
