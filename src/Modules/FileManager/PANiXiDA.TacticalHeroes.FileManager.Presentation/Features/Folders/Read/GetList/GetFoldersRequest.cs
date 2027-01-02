using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetList;

internal sealed record GetFoldersRequest(string? Search = null, FileType? AllowedFileType = null, Guid? UserId = null);
