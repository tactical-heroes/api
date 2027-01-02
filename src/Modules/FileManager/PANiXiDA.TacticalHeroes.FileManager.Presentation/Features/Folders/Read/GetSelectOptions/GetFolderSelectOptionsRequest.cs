using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetSelectOptions;

internal sealed record GetFolderSelectOptionsRequest(
    string? Search = null,
    FileType? AllowedFileType = null,
    Guid? UserId = null);
