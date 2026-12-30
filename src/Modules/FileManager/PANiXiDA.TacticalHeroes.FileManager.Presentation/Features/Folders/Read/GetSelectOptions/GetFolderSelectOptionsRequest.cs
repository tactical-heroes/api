using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetSelectOptions;

public sealed record GetFolderSelectOptionsRequest(
    string? Search = null,
    FileType? AllowedFileType = null,
    Guid? UserId = null);
