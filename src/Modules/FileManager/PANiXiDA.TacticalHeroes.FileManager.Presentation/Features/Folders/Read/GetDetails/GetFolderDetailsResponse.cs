using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetDetails;

public sealed record GetFolderDetailsResponse(
    Guid Id,
    string Name,
    string AllowedFileType,
    string AllowedFileTypeDisplayName,
    Guid? UserId,
    Guid? ParentId,
    string? ParentName,
    IReadOnlyList<FileManagerAction> Actions,
    IReadOnlyList<FileTypeOptionResponse> TypeOptions);
