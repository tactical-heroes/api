using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetDetails;

internal sealed record GetFolderDetailsResponse(
    Guid Id,
    string Name,
    FileType AllowedFileType,
    string AllowedFileTypeDisplayName,
    Guid? UserId,
    Guid? ParentId,
    string? ParentName);
