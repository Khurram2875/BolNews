namespace BolNews.Web.Services;

public static class BrandingExtensions
{
    /// <summary>The publisher's own site name (Publisher Settings), never a built-in brand.</summary>
    public static async Task<string> GetSiteNameAsync(this HttpContext context, CancellationToken cancellationToken = default)
    {
        var profile = await context.RequestServices.GetRequiredService<SiteProfileService>().GetAsync(cancellationToken);
        return string.IsNullOrWhiteSpace(profile.SiteName) ? "Newsroom" : profile.SiteName;
    }
}
