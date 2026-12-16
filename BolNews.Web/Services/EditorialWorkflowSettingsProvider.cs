using BolNews.Application.Interfaces;
using BolNews.Domain.Enums;

namespace BolNews.Web.Services;

public sealed class EditorialWorkflowSettingsProvider(SiteProfileService profiles) : IEditorialWorkflowSettingsProvider
{
    public async Task<EditorialWorkflowMode> GetModeAsync(CancellationToken cancellationToken = default)
    {
        var profile = await profiles.GetAsync(cancellationToken);
        return Enum.IsDefined(profile.EditorialWorkflowMode)
            ? profile.EditorialWorkflowMode
            : EditorialWorkflowMode.AuthorAndSubEditorDirect;
    }
}
