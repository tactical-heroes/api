using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

public sealed record FolderContentsFilter(
    Guid? FolderId = null,
    FileType[]? AllowedFileTypes = null,
    Guid? UserId = null) : IFilter;
