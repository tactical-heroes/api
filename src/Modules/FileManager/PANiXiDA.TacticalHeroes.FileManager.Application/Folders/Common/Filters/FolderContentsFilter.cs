namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

public sealed record FolderContentsFilter(
    Guid? FolderId = null,
    string[]? AllowedFileTypes = null,
    Guid? UserId = null) : IFilter;
