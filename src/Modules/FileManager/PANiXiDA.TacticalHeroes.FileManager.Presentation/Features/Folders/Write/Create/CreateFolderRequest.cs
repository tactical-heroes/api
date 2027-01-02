namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Write.Create;

internal sealed record CreateFolderRequest(
    string Name,
    string AllowedFileType,
    Guid? UserId = null,
    Guid? ParentId = null);
