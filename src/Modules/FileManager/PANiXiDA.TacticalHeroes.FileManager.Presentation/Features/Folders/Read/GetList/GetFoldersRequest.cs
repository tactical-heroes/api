namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetList;

internal sealed record GetFoldersRequest(string? Search = null, string? AllowedFileType = null, Guid? UserId = null);
