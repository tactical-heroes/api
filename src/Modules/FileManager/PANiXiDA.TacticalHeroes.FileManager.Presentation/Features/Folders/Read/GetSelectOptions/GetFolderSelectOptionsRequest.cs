namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetSelectOptions;

public sealed record GetFolderSelectOptionsRequest(
    string? Search = null,
    string? AllowedFileType = null,
    Guid? UserId = null);
