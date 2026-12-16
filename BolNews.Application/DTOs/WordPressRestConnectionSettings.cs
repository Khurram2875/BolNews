namespace BolNews.Application.DTOs;

public sealed class WordPressRestConnectionSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string? ApplicationPassword { get; set; }
    public bool DownloadRemoteMedia { get; set; } = true;
}
