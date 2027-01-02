using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Write.Update;

internal sealed record UpdateFolderRequest(
    string Name,
    FileType AllowedFileType,
    Guid? UserId = null,
    Guid? ParentId = null);
