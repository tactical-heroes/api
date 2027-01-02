using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDetails;

internal sealed record GetFileDetailsResponse(
    Guid Id,
    string Name,
    string Type,
    Guid? FolderId,
    string Status,
    string? ContentType,
    long? Size,
    IReadOnlyList<FileManagerAction> Actions);
