using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;

public sealed record FilesFilter(FileType? Type = null, string? Search = null, Guid? UserId = null) : IFilter;
