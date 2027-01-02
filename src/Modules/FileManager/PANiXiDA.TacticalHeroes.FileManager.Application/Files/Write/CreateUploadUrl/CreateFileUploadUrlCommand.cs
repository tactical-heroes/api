using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Models;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreateUploadUrl;

public sealed record CreateFileUploadUrlCommand(
    string Name,
    FileType Type,
    string ContentType,
    long Size,
    Guid? UserId = null,
    Guid? FolderId = null) : ICommand<Result<FileUploadUrl>>;
