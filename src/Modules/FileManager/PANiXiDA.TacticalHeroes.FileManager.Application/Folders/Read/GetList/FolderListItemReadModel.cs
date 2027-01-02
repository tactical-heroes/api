using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;

public sealed record FolderListItemReadModel(
    Guid Id,
    string Name,
    FileType AllowedFileType,
    string AllowedFileTypeDisplayName,
    Guid? ParentId,
    string? ParentName,
    Guid? UserId = null,
    bool HasContents = false) : IReadModel;
