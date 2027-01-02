using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetList;

internal sealed record FolderListItemResponse(
    Guid Id,
    string Name,
    string AllowedFileType,
    string AllowedFileTypeDisplayName,
    Guid? ParentId,
    string? ParentName,
    IReadOnlyList<FileManagerAction> Actions);
