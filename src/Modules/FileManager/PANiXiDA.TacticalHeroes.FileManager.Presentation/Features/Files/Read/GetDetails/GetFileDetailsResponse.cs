using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDetails;

internal sealed record GetFileDetailsResponse(
    Guid Id,
    string Name,
    FileType Type,
    Guid? FolderId,
    string Status,
    string? ContentType,
    long? Size);
