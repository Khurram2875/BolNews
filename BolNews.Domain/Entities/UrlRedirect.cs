using BolNews.Domain.Entities.Base;

namespace BolNews.Domain.Entities;

public class UrlRedirect : BaseEntity
{
    public string SourcePath { get; set; } = string.Empty;
    public string SourcePathHash { get; set; } = string.Empty;
    public string DestinationUrl { get; set; } = string.Empty;
    public bool IsPermanent { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
}
