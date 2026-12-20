using System.Text.RegularExpressions;
using BolNews.Application.Common.Helpers;
using BolNews.Application.Interfaces;
using BolNews.Domain.Common;
using BolNews.Domain.Entities;
using BolNews.Domain.Enums;
using BolNews.Web.Helpers;
using BolNews.Web.Services;
using BolNews.Web.Services.Tts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp;

namespace BolNews.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public sealed class SiteSettingsController(
    SiteProfileService profiles, IWebHostEnvironment environment, ICategoryService categories,
    TtsKeyProtector keyProtector, ArticleAudioService audio, TtsUsageTracker ttsUsage) : Controller
{
    private static readonly HashSet<string> BrandImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp", ".svg" };

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await profiles.GetAsync(cancellationToken);
        await PopulateOptionsAsync(model.NavigationCategoryIds, cancellationToken);
        return View(model);
    }

    /// <summary>Shows the public site with the posted, unsaved settings. Nothing is saved.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Preview(SiteProfile model, List<int?> navigationCategoryOrder, string? previewPath, CancellationToken cancellationToken)
    {
        var problems = new List<string>();
        model.Style = StyleSettings.Normalize(model.Style);
        problems.AddRange(model.Style.Validate());
        if (!IsColor(model.PrimaryColor) || !IsColor(model.AccentColor)) problems.Add("Brand colors must use the #RRGGBB format.");
        problems.AddRange(CustomCssValidator.Validate(model.CustomCss));
        if (model.BaseFontSizePx < 12 || model.BaseFontSizePx > 24) problems.Add("Base text size must be between 12 and 24 px.");
        if (model.ArticleFontSizePx != 0 && (model.ArticleFontSizePx < 12 || model.ArticleFontSizePx > 40)) problems.Add("Article text size must be 0 or between 12 and 40 px.");
        if (problems.Count > 0)
        {
            var list = string.Concat(problems.Select(p => "<li>" + System.Net.WebUtility.HtmlEncode(p) + "</li>"));
            return Content("<!doctype html><meta charset=\"utf-8\"><body style=\"font-family:sans-serif;padding:16px\"><h3>Preview not available</h3><ul>" + list + "</ul>", "text/html; charset=utf-8");
        }

        // Start from the saved profile so fields not on the form keep their saved values, then apply the posted draft.
        var saved = await profiles.GetAsync(cancellationToken);
        var draft = new SiteProfile();
        foreach (var prop in typeof(SiteProfile).GetProperties().Where(p => p.CanRead && p.CanWrite && p.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.Schema.NotMappedAttribute), true).Length == 0))
            prop.SetValue(draft, prop.GetValue(model));
        draft.Id = saved.Id;
        draft.NavigationCategoryIds = string.Join(',', navigationCategoryOrder.Where(id => id.HasValue).Select(id => id!.Value).Distinct().Take(9));
        draft.ThemeName = PublisherThemeCatalog.NormalizeTheme(model.ThemeName);
        draft.FontFamily = PublisherThemeCatalog.NormalizeFont(model.FontFamily);
        draft.LanguageCode = PublisherThemeCatalog.NormalizeLanguage(model.LanguageCode);
        draft.Style = StyleSettings.Normalize(model.Style);
        draft.Blocks = CleanBlocks(model.Blocks, out _);
        draft.HomeLayout = HomeLayoutSettings.Normalize(model.HomeLayout);
        draft.Video = VideoCarouselSettings.Normalize(model.Video);
        draft.EmailSettingsJson = saved.EmailSettingsJson; // previews never touch or expose the email password
        draft.TtsSettingsJson = saved.TtsSettingsJson; // previews never touch or expose the text-to-speech key

        var token = profiles.StorePreview(draft);
        Response.Cookies.Append(SiteProfileService.PreviewCookie, token, new CookieOptions
        {
            HttpOnly = true, SameSite = SameSiteMode.Lax, Path = "/", IsEssential = true,
            Expires = DateTimeOffset.UtcNow.AddMinutes(30), Secure = Request.IsHttps
        });
        var path = string.IsNullOrWhiteSpace(previewPath) ? "/" : previewPath.Trim();
        if (!path.StartsWith('/') || path.StartsWith("//") || path.StartsWith("/\\") || path.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
            path = "/";
        return LocalRedirect(path);
    }

    /// <summary>Runs every slot through the allow-list sanitiser (no scripts, iframes, forms or inline layout styles).</summary>
    private static CustomBlocks CleanBlocks(CustomBlocks? posted, out List<string> problems)
    {
        problems = new List<string>();
        var clean = new CustomBlocks();
        foreach (var (key, label, _) in CustomBlocks.Slots)
        {
            var raw = posted?.Get(key);
            if (raw is { Length: > CustomBlocks.MaxLength })
            {
                problems.Add($"{label}: block is longer than {CustomBlocks.MaxLength:N0} characters.");
                raw = raw[..CustomBlocks.MaxLength];
            }
            var cleaned = LiveHtml.Sanitize(raw);
            clean.Set(key, LiveHtml.HasContent(cleaned) ? cleaned : null);
        }
        return clean;
    }

    [HttpGet]
    public IActionResult StopPreview()
    {
        Response.Cookies.Delete(SiteProfileService.PreviewCookie, new CookieOptions { Path = "/" });
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RestoreVersion(int id, CancellationToken cancellationToken)
    {
        var ok = await profiles.RestoreAsync(id, User.Identity?.Name, cancellationToken);
        TempData[ok ? "SuccessMessage" : "ErrorMessage"] = ok ? $"Style version #{id} restored. Changes are visible immediately." : "That version could not be restored.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetStyle(CancellationToken cancellationToken)
    {
        await profiles.ResetStyleAsync(User.Identity?.Name, cancellationToken);
        TempData["SuccessMessage"] = "Style controls, custom CSS and text sizes were reset to the theme defaults. The previous state is in version history.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(3_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 3_000_000)]
    public async Task<IActionResult> UploadBrandAsset(IFormFile? upload, string? target, CancellationToken cancellationToken)
    {
        if (target is not ("HeaderLogoUrl" or "FooterLogoUrl" or "FaviconUrl"))
            return BadRequest(new { error = "Choose a supported publisher image field." });
        if (upload is null || upload.Length == 0)
            return BadRequest(new { error = "Choose an image file to upload." });

        var extension = Path.GetExtension(upload.FileName);
        var isIco = target == "FaviconUrl" && extension.Equals(".ico", StringComparison.OrdinalIgnoreCase);
        if (!BrandImageExtensions.Contains(extension) && !isIco)
            return BadRequest(new { error = target == "FaviconUrl" ? "Upload a JPG, PNG, WEBP, SVG, or ICO image." : "Upload a JPG, PNG, WEBP, or SVG image." });

        if (upload.Length > 2 * 1024 * 1024)
            return BadRequest(new { error = "The image must be 2 MB or smaller." });

        if (extension.Equals(".svg", StringComparison.OrdinalIgnoreCase))
        {
            if (upload.Length > 512 * 1024)
                return BadRequest(new { error = "An SVG logo must be 512 KB or smaller." });
            await using var svgStream = upload.OpenReadStream();
            if (!SvgValidator.IsValid(svgStream, out var svgError))
                return BadRequest(new { error = svgError });
        }
        else if (isIco)
        {
            await using var stream = upload.OpenReadStream();
            var header = new byte[6];
            var read = await stream.ReadAsync(header, cancellationToken);
            if (read != header.Length || header[0] != 0 || header[1] != 0 || header[2] != 1 || header[3] != 0 || header[4] == 0 || header[5] == 0)
                return BadRequest(new { error = "The selected ICO file is invalid." });
        }
        else if (!ImageValidator.IsValid(upload, out var validationError))
        {
            return BadRequest(new { error = validationError });
        }
        else
        {
            try
            {
                await using var imageStream = upload.OpenReadStream();
                using var image = await Image.LoadAsync(imageStream, cancellationToken);
                if (image.Width > 6000 || image.Height > 6000)
                    return BadRequest(new { error = "Image dimensions must be 6000 pixels or smaller." });
            }
            catch (UnknownImageFormatException)
            {
                return BadRequest(new { error = "The selected file is not a supported image." });
            }
            catch (InvalidImageContentException)
            {
                return BadRequest(new { error = "The selected image file is damaged or invalid." });
            }
        }

        var safeExtension = extension.ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{safeExtension}";
        var uploadDirectory = Path.Combine(environment.WebRootPath, "uploads", "brand");
        Directory.CreateDirectory(uploadDirectory);
        var destination = Path.GetFullPath(Path.Combine(uploadDirectory, fileName));
        var expectedDirectory = Path.GetFullPath(uploadDirectory) + Path.DirectorySeparatorChar;
        if (!destination.StartsWith(expectedDirectory, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Invalid file name." });

        await using (var output = System.IO.File.Create(destination))
            await upload.CopyToAsync(output, cancellationToken);

        return Ok(new { path = $"/uploads/brand/{fileName}" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SiteProfile model, List<int?> navigationCategoryOrder, CancellationToken cancellationToken)
    {
        var availableCategories = await categories.GetParentCategoriesWithChildrenAsync();
        var selectableCategories = availableCategories
            .Where(category => !string.Equals(category.Slug, "latest-news", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var validCategoryIds = selectableCategories.Select(x => x.Id).ToHashSet();
        var selectedCategoryIds = navigationCategoryOrder
            .Where(id => id.HasValue && validCategoryIds.Contains(id.Value))
            .Select(id => id!.Value)
            .Distinct()
            .Take(9)
            .ToList();
        model.NavigationCategoryIds = string.Join(',', selectedCategoryIds);
        await PopulateOptionsAsync(model.NavigationCategoryIds, cancellationToken, selectedCategoryIds);

        if (string.IsNullOrWhiteSpace(model.SiteName) || string.IsNullOrWhiteSpace(model.ShortName))
            ModelState.AddModelError(nameof(model.SiteName), "Enter the publisher name and short name.");
        if (!Enum.IsDefined(model.EditorialWorkflowMode))
            ModelState.AddModelError(nameof(model.EditorialWorkflowMode), "Choose a supported editorial workflow.");
        if (!IsColor(model.PrimaryColor) || !IsColor(model.AccentColor))
            ModelState.AddModelError(nameof(model.PrimaryColor), "Brand colors must use the #RRGGBB format.");
        if (!PublisherThemeCatalog.ThemeNames.Contains(model.ThemeName, StringComparer.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.ThemeName), "Choose a supported theme.");
        if (!PublisherThemeCatalog.FontNames.Contains(model.FontFamily, StringComparer.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.FontFamily), "Choose a supported font family.");
        if (model.BaseFontSizePx < 12 || model.BaseFontSizePx > 24)
            ModelState.AddModelError(nameof(model.BaseFontSizePx), "Base text size must be between 12 and 24 px.");
        if (model.ArticleFontSizePx != 0 && (model.ArticleFontSizePx < 12 || model.ArticleFontSizePx > 40))
            ModelState.AddModelError(nameof(model.ArticleFontSizePx), "Article text size must be 0 (theme default) or between 12 and 40 px.");
        if (!PublisherThemeCatalog.Languages.Contains(model.LanguageCode, StringComparer.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.LanguageCode), "Choose a supported site language.");
        if (!IsSafeUrlOrPath(model.HeaderLogoUrl) || !IsSafeUrlOrPath(model.FooterLogoUrl) || !IsSafeUrlOrPath(model.FaviconUrl) || !IsSafeUrlOrPath(model.LiveStreamUrl) || !IsSafeUrlOrPath(model.LiveVideoEmbedUrl) || !IsSafeUrlOrPath(model.LiveThumbnailUrl))
            ModelState.AddModelError(string.Empty, "Logo, favicon, thumbnail, and live links must be local paths or HTTPS URLs.");
        if (!string.IsNullOrWhiteSpace(model.LiveVideoEmbedUrl) && !IsHttpsUrl(model.LiveVideoEmbedUrl))
            ModelState.AddModelError(nameof(model.LiveVideoEmbedUrl), "The live player embed URL must use HTTPS.");
        if (!string.IsNullOrWhiteSpace(model.UrduEditionUrl) && !IsHttpsUrl(model.UrduEditionUrl))
            ModelState.AddModelError(nameof(model.UrduEditionUrl), "Other edition links must be HTTPS URLs.");
        if (!IsValidFooterLinks(model.NavigationExtraLinks) || (model.NavigationExtraLinks ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length > 5)
            ModelState.AddModelError(nameof(model.NavigationExtraLinks), "Extra menu links: up to 5, one per line as Label|/local-path or Label|https://external-url.");
        if (!IsValidFooterLinks(model.FooterColumnOneLinks) || !IsValidFooterLinks(model.FooterColumnTwoLinks) || !IsValidFooterLinks(model.FooterColumnThreeLinks))
            ModelState.AddModelError(string.Empty, "Footer links must use one Label|/local-path or Label|https://external-url per line.");
        if (!string.IsNullOrWhiteSpace(model.AdScriptUrl) && !IsHttpsUrl(model.AdScriptUrl))
            ModelState.AddModelError(nameof(model.AdScriptUrl), "The ad provider script must be an HTTPS URL.");
        foreach (var problem in CustomCssValidator.Validate(model.CustomCss))
            ModelState.AddModelError(nameof(model.CustomCss), problem);
        model.Style = StyleSettings.Normalize(model.Style);
        foreach (var problem in model.Style.Validate())
            ModelState.AddModelError(string.Empty, problem);
        model.HomeLayout = HomeLayoutSettings.Normalize(model.HomeLayout);
        var rawDetails = model.Video?.DetailsUrlPattern;
        model.Video = VideoCarouselSettings.Normalize(model.Video);
        if (!VideoCarouselSettings.IsValidDetailsPattern(rawDetails))
            ModelState.AddModelError("Video.DetailsUrlPattern", "The video details link must start with / or https://");
        var mediaLibrary = HttpContext.RequestServices.GetRequiredService<BolNews.Application.Interfaces.IMediaLibraryService>();
        for (var i = 0; i < model.Video.Sources.Count; i++)
        {
            var source = model.Video.Sources[i];
            if (source.IsMedia)
            {
                var asset = await mediaLibrary.GetByIdAsync(source.MediaAssetId!.Value);
                if (asset is null || asset.MediaType != BolNews.Domain.Enums.MediaType.Video)
                    ModelState.AddModelError(string.Empty, $"Video {i + 1}: that media library video no longer exists. Remove it from the list.");
                else
                    source.Label = string.IsNullOrWhiteSpace(asset.Caption) ? (source.Label ?? asset.OriginalFileName) : asset.Caption.Trim();
                continue;
            }
            var check = BolNews.Web.Services.Video.YoutubeUrl.Parse(source.Url, source.IsShort);
            if (!check.IsValid)
                ModelState.AddModelError(string.Empty, $"Video {i + 1}: {check.Error}");
        }
        model.Blocks = CleanBlocks(model.Blocks, out var blockProblems);
        foreach (var problem in blockProblems)
            ModelState.AddModelError(string.Empty, problem);
        foreach (var (field, url) in new[]
        {
            (nameof(model.WhatsAppUrl), model.WhatsAppUrl), (nameof(model.FacebookUrl), model.FacebookUrl),
            (nameof(model.XUrl), model.XUrl), (nameof(model.YouTubeUrl), model.YouTubeUrl),
            (nameof(model.InstagramUrl), model.InstagramUrl), (nameof(model.TikTokUrl), model.TikTokUrl)
        })
        {
            if (!string.IsNullOrWhiteSpace(url) && !IsHttpsUrl(url))
                ModelState.AddModelError(field, "Social links must be HTTPS URLs.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var savedProfile = await profiles.GetAsync(cancellationToken);
        model.Tts = MergeTts(model.Tts, savedProfile.Tts);
        model.Email = MergeEmail(model.Email, savedProfile.Email);
        model.Id = 1;
        model.ThemeName = PublisherThemeCatalog.NormalizeTheme(model.ThemeName);
        model.FontFamily = PublisherThemeCatalog.NormalizeFont(model.FontFamily);
        model.LanguageCode = PublisherThemeCatalog.NormalizeLanguage(model.LanguageCode);
        await profiles.SaveAsync(model, cancellationToken, User.Identity?.Name);
        TempData["SuccessMessage"] = "Publisher settings saved. Changes are visible immediately.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Applies the posted text-to-speech choices to the saved ones. The key is stored encrypted, never echoed back, and only replaced when a new one is typed.</summary>
    private TtsSettings MergeTts(TtsSettings? posted, TtsSettings saved)
    {
        var result = TtsSettings.Normalize(posted);
        var newKey = result.NewApiKey;
        var clear = result.ClearApiKey;
        result.NewApiKey = null;
        result.ClearApiKey = false;

        var newGemini = result.NewGeminiKey;
        var clearGemini = result.ClearGeminiKey;
        result.NewGeminiKey = null;
        result.ClearGeminiKey = false;
        result.GeminiKeyProtected = clearGemini ? null : saved.GeminiKeyProtected; // never taken from the posted form
        if (!string.IsNullOrWhiteSpace(newGemini))
            result.GeminiKeyProtected = keyProtector.Protect(newGemini);

        var providerChanged = !string.IsNullOrEmpty(result.Provider) && !string.Equals(result.Provider, saved.Provider, StringComparison.Ordinal) && saved.HasApiKey;
        result.ApiKeyProtected = (clear || providerChanged) ? null : saved.ApiKeyProtected;
        if (!string.IsNullOrWhiteSpace(newKey))
            result.ApiKeyProtected = keyProtector.Protect(newKey);
        return result;
    }

    /// <summary>Applies the posted email settings. The password is stored encrypted, never echoed back, and only replaced when a new one is typed.</summary>
    private EmailSettings MergeEmail(EmailSettings? posted, EmailSettings saved)
    {
        var result = EmailSettings.Normalize(posted);
        var newPassword = result.NewPassword;
        var clear = result.ClearPassword;
        result.NewPassword = null;
        result.ClearPassword = false;
        result.PasswordProtected = clear ? null : saved.PasswordProtected; // never taken from the posted form
        if (!string.IsNullOrWhiteSpace(newPassword))
            result.PasswordProtected = keyProtector.Protect(newPassword);
        return result;
    }

    /// <summary>Sends a short test message to the signed-in administrator using the saved email settings.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TestEmail(CancellationToken cancellationToken)
    {
        var to = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(to) || !to.Contains('@'))
            return StatusCode(400, "Your account has no email address to send the test to.");
        var mail = HttpContext.RequestServices.GetRequiredService<PublisherEmailService>();
        if (!await mail.IsConfiguredAsync(cancellationToken))
            return StatusCode(400, "Save the mail server and the sender address first, then try again.");
        try
        {
            var site = (await profiles.GetAsync(cancellationToken)).SiteName;
            await mail.SendAsync(to, $"{site} - test email", $"<p>This is a test message from {System.Net.WebUtility.HtmlEncode(site)}. Your email settings work.</p>");
            return Ok($"A test email was sent to {to}. Check the inbox (and spam folder).");
        }
        catch (Exception ex)
        {
            return StatusCode(502, "The mail server refused or could not be reached: " + ex.Message);
        }
    }

    /// <summary>Speaks a short sample with the saved provider settings so the publisher can confirm key, voice and region work.</summary>
    [HttpGet]
    public async Task<IActionResult> TestVoice(CancellationToken cancellationToken)
    {
        var profile = await profiles.GetAsync(cancellationToken);
        var tts = profile.Tts;
        if (!tts.IsConfigured || audio.Provider(tts.Provider) is not { } provider)
            return StatusCode(400, "Save a provider, API key and voice first (Azure also needs a region; ElevenLabs needs a voice ID).");
        var apiKey = keyProtector.Unprotect(tts.ApiKeyProtected);
        if (apiKey is null)
            return StatusCode(400, "The saved API key could not be read. Enter it again and save.");

        var language = profile.LanguageCode == "ur" ? "ur" : "en";
        var sample = language == "ur"
            ? "یہ آواز کی جانچ کے لیے ایک مختصر جملہ ہے۔"
            : "This is a short sentence to test the selected voice.";
        try
        {
            var bytes = await ArticleAudioService.SynthesizeAsync(provider, sample, tts, apiKey, language, cancellationToken);
            return File(bytes, "audio/mpeg");
        }
        catch (TtsException ex)
        {
            return StatusCode(502, ex.Message);
        }
    }

    private async Task PopulateOptionsAsync(string? navigationCategoryIds, CancellationToken cancellationToken, IReadOnlyCollection<int>? postedIds = null)
    {
        ViewBag.Versions = await profiles.GetVersionsAsync(cancellationToken);
        ViewBag.TtsProviders = HttpContext.RequestServices.GetServices<ITtsProvider>().ToList();
        ViewBag.TtsUsed = ttsUsage.UsedThisMonth();
        ViewBag.Themes = PublisherThemeCatalog.ThemeNames;
        ViewBag.FontFamilies = PublisherThemeCatalog.FontNames;
        var allCategories = await categories.GetParentCategoriesWithChildrenAsync();
        ViewBag.NavigationCategories = allCategories
            .Where(category => !string.Equals(category.Slug, "latest-news", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (postedIds is not null)
        {
            ViewBag.NavigationCategoryOrder = postedIds;
            return;
        }

        var ids = string.IsNullOrWhiteSpace(navigationCategoryIds)
            ? Array.Empty<int>()
            : navigationCategoryIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(value => int.TryParse(value, out var id) ? id : 0)
                .Where(id => id > 0)
                .ToArray();
        if (navigationCategoryIds is null)
        {
            var legacySlugs = new[] { "pakistan", "world", "sports", "entertainment", "business", "lifestyle", "technology" };
            ids = legacySlugs.Select(slug => allCategories.FirstOrDefault(x => string.Equals(x.Slug, slug, StringComparison.OrdinalIgnoreCase))?.Id ?? 0)
                .Where(id => id > 0).ToArray();
        }
        var validIds = allCategories.Select(x => x.Id).ToHashSet();
        ViewBag.NavigationCategoryOrder = ids.Where(validIds.Contains).Distinct().Take(9).ToArray();
    }

    private static bool IsColor(string? value) =>
        !string.IsNullOrWhiteSpace(value) && Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$");

    private static bool IsSafeUrlOrPath(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (value.StartsWith('/') || value.StartsWith("~/", StringComparison.Ordinal)) return true;
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
    }

    private static bool IsHttpsUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    private static bool IsValidFooterLinks(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;
        foreach (var line in value.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split('|', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1])) return false;
            var target = parts[1];
            if (target.StartsWith('/') && !target.StartsWith("//", StringComparison.Ordinal)) continue;
            if (!IsHttpsUrl(target)) return false;
        }
        return true;
    }
}
