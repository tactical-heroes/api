using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetList;

public sealed record GetFilesRequest(FileType? Type = null, string? Search = null, Guid? UserId = null);
