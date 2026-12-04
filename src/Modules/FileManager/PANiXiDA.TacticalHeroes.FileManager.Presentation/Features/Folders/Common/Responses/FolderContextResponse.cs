namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Common.Responses;

public sealed record FolderContextResponse(
    Guid Id,
    string Name,
    Guid? ParentId,
    string? ParentName);
