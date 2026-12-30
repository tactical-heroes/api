using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetDetails;

public sealed record GetFolderDetailsResponse(
    Guid Id,
    string Name,
    FileType AllowedFileType,
    Guid? UserId,
    Guid? ParentId,
    string? ParentName);
