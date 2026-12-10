namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record FolderContextResponse(
    Guid Id,
    string Name,
    Guid? ParentId,
    string? ParentName);
