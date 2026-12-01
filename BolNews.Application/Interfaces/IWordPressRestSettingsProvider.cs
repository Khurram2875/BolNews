using BolNews.Application.DTOs;

namespace BolNews.Application.Interfaces;

public interface IWordPressRestSettingsProvider
{
    Task<WordPressRestConnectionSettings> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(WordPressRestConnectionSettings settings, string? updatedBy, CancellationToken cancellationToken = default);
}
