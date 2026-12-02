namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record FolderContextResponse(
    Guid Id,
    string Name,
    string AllowedFileType,
    Guid? UserId,
    Guid? ParentId,
    string? ParentName);
