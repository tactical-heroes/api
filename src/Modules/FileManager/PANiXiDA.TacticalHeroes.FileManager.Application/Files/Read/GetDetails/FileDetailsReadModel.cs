using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDetails;

public sealed record FileDetailsReadModel(
    Guid Id,
    string Name,
    FileType Type,
    Guid? UserId,
    Guid? FolderId,
    FileStatus Status,
    string? ContentType,
    long? Size,
    bool HasActiveVersion = false) : IReadModel;
