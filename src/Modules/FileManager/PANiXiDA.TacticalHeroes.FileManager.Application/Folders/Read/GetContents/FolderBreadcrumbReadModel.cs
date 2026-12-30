using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record FolderBreadcrumbReadModel(
    Guid Id,
    string Name,
    Guid? ParentId,
    FileType AllowedFileType,
    Guid? UserId,
    int Depth) : IReadModel;
