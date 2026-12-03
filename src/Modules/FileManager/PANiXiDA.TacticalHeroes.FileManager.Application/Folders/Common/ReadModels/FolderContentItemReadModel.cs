namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;

public sealed record FolderContentItemReadModel(
    Guid Id,
    string Name,
    bool IsFolder,
    string Type,
    string TypeDisplayName,
    Guid? UserId,
    string? ContentType,
    long? Size) : IReadModel;
