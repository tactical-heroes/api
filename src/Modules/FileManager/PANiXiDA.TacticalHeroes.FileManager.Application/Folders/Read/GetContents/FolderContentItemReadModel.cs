using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record FolderContentItemReadModel(
    Guid Id,
    string Name,
    bool IsFolder,
    FileType Type,
    string TypeDisplayName,
    Guid? UserId,
    string? ContentType,
    long? Size,
    FileStatus? Status = null,
    bool HasActiveVersion = false,
    bool HasContents = false) : IReadModel;
