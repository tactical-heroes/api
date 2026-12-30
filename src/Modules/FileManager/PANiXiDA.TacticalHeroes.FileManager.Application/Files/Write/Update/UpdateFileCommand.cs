using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.Update;

public sealed record UpdateFileCommand(
    Guid Id,
    string Name,
    FileType Type,
    Guid? UserId = null,
    Guid? FolderId = null) : ICommand<Result>;
