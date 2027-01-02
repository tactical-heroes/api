namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Write.Update;

internal sealed record UpdateFolderRequest(
    string Name,
    string AllowedFileType,
    Guid? UserId = null,
    Guid? ParentId = null);
