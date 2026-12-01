using System.Text.Json;
using System.Text.Json.Serialization;

namespace BolNews.Domain.Entities;

/// <summary>
/// Outgoing email (SMTP) chosen by the publisher. Used for password reset and notifications. The password is only ever stored
/// encrypted (<see cref="PasswordProtected"/>); <see cref="NewPassword"/> just carries a freshly typed one from the form.
/// </summary>
public class EmailSettings
{
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    /// <summary>Legacy TLS flag retained for older stored profiles; new settings use SecurityMode.</summary>
    public bool EnableSsl { get; set; } = true;
    public SmtpSecurityMode SecurityMode { get; set; } = SmtpSecurityMode.StartTls;
    public string Username { get; set; } = string.Empty;
    public string? PasswordProtected { get; set; }
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;

    [JsonIgnore] public string? NewPassword { get; set; }
    [JsonIgnore] public bool ClearPassword { get; set; }
    [JsonIgnore] public bool HasPassword => !string.IsNullOrWhiteSpace(PasswordProtected);

    /// <summary>True when a server and a sender address are present, i.e. email can be sent.</summary>
    [JsonIgnore]
    public bool IsConfigured => !string.IsNullOrWhiteSpace(SmtpHost) && !string.IsNullOrWhiteSpace(FromEmail);

    public string ToJson() => JsonSerializer.Serialize(this);

    public static EmailSettings FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new EmailSettings();
        try
        {
            using var document = JsonDocument.Parse(json);
            var settings = JsonSerializer.Deserialize<EmailSettings>(json);
            if (settings != null && !document.RootElement.TryGetProperty(nameof(SecurityMode), out _))
                settings.SecurityMode = settings.EnableSsl ? SmtpSecurityMode.StartTls : SmtpSecurityMode.None;
            return Normalize(settings);
        }
        catch (JsonException) { return new EmailSettings(); }
    }

    public static EmailSettings Normalize(EmailSettings? value)
    {
        var s = value ?? new EmailSettings();
        s.SmtpHost = (s.SmtpHost ?? string.Empty).Trim();
        s.SmtpPort = s.SmtpPort is > 0 and < 65536 ? s.SmtpPort : 587;
        s.Username = (s.Username ?? string.Empty).Trim();
        s.FromEmail = (s.FromEmail ?? string.Empty).Trim();
        s.FromName = (s.FromName ?? string.Empty).Trim();
        if (!Enum.IsDefined(s.SecurityMode)) s.SecurityMode = SmtpSecurityMode.StartTls;
        return s;
    }
}

public enum SmtpSecurityMode
{
    None,
    StartTls,
    StartTlsWhenAvailable,
    SslOnConnect
}
