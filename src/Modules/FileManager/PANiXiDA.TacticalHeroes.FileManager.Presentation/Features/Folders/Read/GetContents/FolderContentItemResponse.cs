using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

internal sealed record FolderContentItemResponse(
    Guid Id,
    string Name,
    bool IsFolder,
    string Type,
    string TypeDisplayName,
    Guid? UserId,
    string? ContentType,
    long? Size,
    IReadOnlyList<FileManagerAction> Actions);
