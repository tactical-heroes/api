using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetList;

internal sealed record FolderListItemResponse(
    Guid Id,
    string Name,
    FileType AllowedFileType,
    string AllowedFileTypeDisplayName,
    Guid? ParentId,
    string? ParentName);
