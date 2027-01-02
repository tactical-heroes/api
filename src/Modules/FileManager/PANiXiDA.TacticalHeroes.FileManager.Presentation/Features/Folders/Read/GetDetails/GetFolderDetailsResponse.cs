using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetDetails;

internal sealed record GetFolderDetailsResponse(
    Guid Id,
    string Name,
    string AllowedFileType,
    string AllowedFileTypeDisplayName,
    Guid? UserId,
    Guid? ParentId,
    string? ParentName,
    IReadOnlyList<FileManagerAction> Actions);
