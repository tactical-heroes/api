using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Write.Create;

internal sealed record CreateFolderRequest(
    string Name,
    FileType AllowedFileType,
    Guid? UserId = null,
    Guid? ParentId = null);
