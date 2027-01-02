using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

internal sealed record FolderContentItemResponse(
    Guid Id,
    string Name,
    bool IsFolder,
    FileType Type,
    string TypeDisplayName,
    Guid? UserId,
    string? ContentType,
    long? Size);
