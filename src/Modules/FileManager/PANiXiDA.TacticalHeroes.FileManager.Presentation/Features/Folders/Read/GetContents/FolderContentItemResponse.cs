namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record FolderContentItemResponse(
    Guid Id,
    string Name,
    bool IsFolder,
    string Type,
    string? ContentType,
    long? Size);
