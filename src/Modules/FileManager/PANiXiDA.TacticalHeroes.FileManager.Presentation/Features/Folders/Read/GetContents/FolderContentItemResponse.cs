namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record FolderContentItemResponse(
    Guid Id,
    string Name,
    string Kind,
    string Type,
    string? Status,
    string? ContentType,
    long? Size);
