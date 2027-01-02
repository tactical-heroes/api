using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Write.Create;

public sealed record CreateFolderCommand(
    string Name,
    FileType AllowedFileType,
    Guid? UserId,
    Guid? ParentId) : ICommand<Result<Guid>>;
