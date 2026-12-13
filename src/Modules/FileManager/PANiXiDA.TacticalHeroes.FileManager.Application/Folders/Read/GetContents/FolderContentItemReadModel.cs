namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record FolderContentItemReadModel(
    Guid Id,
    string Name,
    bool IsFolder,
    string Type,
    string TypeDisplayName,
    Guid? UserId,
    string? ContentType,
    long? Size) : IReadModel;
