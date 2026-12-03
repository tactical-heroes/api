namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Common.Responses;

public sealed record FolderContentItemResponse(
    Guid Id,
    string Name,
    bool IsFolder,
    string Type,
    string TypeDisplayName,
    Guid? UserId,
    string? ContentType,
    long? Size);
