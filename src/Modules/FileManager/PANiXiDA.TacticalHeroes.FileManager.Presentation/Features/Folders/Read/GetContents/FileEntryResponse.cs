namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record FileEntryResponse(
    Guid Id,
    string Name,
    string? Status,
    string? ContentType,
    long? Size);
