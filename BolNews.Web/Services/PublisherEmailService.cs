using BolNews.Application.Interfaces;
using BolNews.Domain.Entities;
using BolNews.Infrastructure.Services;
using BolNews.Web.Services.Tts;
using Microsoft.Extensions.Options;

namespace BolNews.Web.Services;

/// <summary>Tells the site whether email can be sent, so password-reset links appear only when they will work.</summary>
public interface IEmailAvailability
{
    Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Sends email with the SMTP settings the publisher saved in Publisher Settings. If none are saved it falls back to the server's
/// <c>Email__*</c> environment settings (written by the installer), so older installations keep working.
/// </summary>
public sealed class PublisherEmailService(SiteProfileService profiles, TtsKeyProtector protector, IOptions<EmailOptions> fallback) : IEmailService, IEmailAvailability
{
    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default) =>
        await ResolveAsync(cancellationToken) is not null;

    public async Task SendAsync(string toEmail, string subject, string htmlBody)
    {
        var options = await ResolveAsync(CancellationToken.None)
            ?? throw new InvalidOperationException("Email is not set up. Add the SMTP settings in Publisher Settings.");
        await new SmtpEmailService(Options.Create(options)).SendAsync(toEmail, subject, htmlBody);
    }

    private async Task<EmailOptions?> ResolveAsync(CancellationToken ct)
    {
        var profile = await profiles.GetAsync(ct);
        var saved = profile.Email;
        var env = fallback.Value;
        var siteName = string.IsNullOrWhiteSpace(profile.SiteName) ? "Newsroom" : profile.SiteName;

        if (saved.IsConfigured)
        {
            return new EmailOptions
            {
                SmtpHost = saved.SmtpHost,
                SmtpPort = saved.SmtpPort,
                EnableSsl = saved.EnableSsl,
                SecurityMode = saved.SecurityMode,
                SmtpUsername = saved.Username,
                SmtpPassword = protector.Unprotect(saved.PasswordProtected) ?? string.Empty,
                FromEmail = saved.FromEmail,
                FromName = string.IsNullOrWhiteSpace(saved.FromName) ? siteName : saved.FromName,
                PublicBaseUrl = env.PublicBaseUrl
            };
        }

        if (!string.IsNullOrWhiteSpace(env.SmtpHost) && !string.IsNullOrWhiteSpace(env.FromEmail))
            return env;
        return null;
    }
}
