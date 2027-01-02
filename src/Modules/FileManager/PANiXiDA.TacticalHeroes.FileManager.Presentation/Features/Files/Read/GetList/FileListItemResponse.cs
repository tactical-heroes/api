using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetList;

internal sealed record FileListItemResponse(
    Guid Id,
    string Name,
    string Type,
    string Status,
    string? ContentType,
    long? Size,
    IReadOnlyList<FileManagerAction> Actions);
