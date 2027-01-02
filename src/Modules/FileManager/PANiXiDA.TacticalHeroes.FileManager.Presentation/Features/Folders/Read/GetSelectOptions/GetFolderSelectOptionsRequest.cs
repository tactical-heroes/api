namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetSelectOptions;

internal sealed record GetFolderSelectOptionsRequest(
    string? Search = null,
    string? AllowedFileType = null,
    Guid? UserId = null);
