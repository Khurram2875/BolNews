namespace BolNews.Domain.Enums;

/// <summary>Publisher-selected article publishing and review policy.</summary>
public enum EditorialWorkflowMode
{
    AuthorDirect = 0,
    AuthorAndSubEditorDirect = 1,
    LegacyEditorial = 2
}
