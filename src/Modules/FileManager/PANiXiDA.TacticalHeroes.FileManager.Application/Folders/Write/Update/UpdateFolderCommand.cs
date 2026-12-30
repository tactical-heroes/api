using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Write.Update;

public sealed record UpdateFolderCommand(
    Guid Id,
    string Name,
    FileType AllowedFileType,
    Guid? UserId = null,
    Guid? ParentId = null) : ICommand<Result>;
