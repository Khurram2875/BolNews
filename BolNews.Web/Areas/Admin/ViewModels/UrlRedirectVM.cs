using System.ComponentModel.DataAnnotations;

namespace BolNews.Web.Areas.Admin.ViewModels;

public class UrlRedirectVM
{
    public int? Id { get; set; }

    [Required, StringLength(700)]
    [Display(Name = "Redirect from")]
    public string SourceUrl { get; set; } = string.Empty;

    [Required, StringLength(2048)]
    [Display(Name = "Redirect to")]
    public string DestinationUrl { get; set; } = string.Empty;

    [Display(Name = "Permanent redirect (301)")]
    public bool IsPermanent { get; set; } = true;

    [Display(Name = "Enabled")]
    public bool IsEnabled { get; set; } = true;
}
