using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDetails;

internal sealed record GetFileDetailsResponse(
    Guid Id,
    string Name,
    string Type,
    Guid? FolderId,
    FileStatus Status,
    string? ContentType,
    long? Size,
    IReadOnlyList<FileManagerAction> Actions);
