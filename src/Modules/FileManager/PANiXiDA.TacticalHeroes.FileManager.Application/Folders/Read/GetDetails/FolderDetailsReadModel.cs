using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;

public sealed record FolderDetailsReadModel(
    Guid Id,
    string Name,
    FileType AllowedFileType,
    string AllowedFileTypeDisplayName,
    Guid? UserId,
    Guid? ParentId,
    string? ParentName,
    bool HasContents = false) : IReadModel;
