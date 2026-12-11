namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

public sealed record FolderContentsReadFilter(
    Guid? FolderId,
    string[] AllowedFileTypes,
    Guid? UserId) : IFilter;
