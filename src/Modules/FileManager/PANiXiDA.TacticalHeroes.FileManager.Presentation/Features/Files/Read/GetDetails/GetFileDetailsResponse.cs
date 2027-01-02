using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDetails;

public sealed record GetFileDetailsResponse(
    Guid Id,
    string Name,
    string Type,
    Guid? FolderId,
    FileStatus Status,
    string? ContentType,
    long? Size,
    IReadOnlyList<FileManagerAction> Actions,
    IReadOnlyList<FileTypeOptionResponse> TypeOptions);
