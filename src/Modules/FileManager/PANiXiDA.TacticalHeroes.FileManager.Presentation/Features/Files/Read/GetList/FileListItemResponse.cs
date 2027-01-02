using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetList;

internal sealed record FileListItemResponse(
    Guid Id,
    string Name,
    string Type,
    FileStatus Status,
    string? ContentType,
    long? Size,
    IReadOnlyList<FileManagerAction> Actions);
