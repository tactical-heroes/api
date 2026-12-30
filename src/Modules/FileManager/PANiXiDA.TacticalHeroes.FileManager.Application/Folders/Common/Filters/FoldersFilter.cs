using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

public sealed record FoldersFilter(
    string? Search = null,
    FileType? AllowedFileType = null,
    Guid? UserId = null) : IFilter;
