using BolNews.Domain.Enums;

namespace BolNews.Application.Interfaces;

public interface IEditorialWorkflowSettingsProvider
{
    Task<EditorialWorkflowMode> GetModeAsync(CancellationToken cancellationToken = default);
}
