using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;

public sealed record FolderDetailsReadModel(
    Guid Id,
    string Name,
    FileType AllowedFileType,
    Guid? UserId,
    Guid? ParentId,
    string? ParentName) : IReadModel;
