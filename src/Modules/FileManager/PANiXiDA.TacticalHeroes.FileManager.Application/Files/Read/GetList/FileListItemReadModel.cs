using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetList;

public sealed record FileListItemReadModel(
    Guid Id,
    string Name,
    FileType Type,
    FileStatus Status,
    string? ContentType,
    long? Size,
    Guid? UserId = null,
    bool HasActiveVersion = false) : IReadModel;
