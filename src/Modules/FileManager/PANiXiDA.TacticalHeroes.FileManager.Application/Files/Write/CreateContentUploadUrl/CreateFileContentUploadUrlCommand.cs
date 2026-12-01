using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Models;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreateContentUploadUrl;

public sealed record CreateFileContentUploadUrlCommand(
    Guid Id,
    string ContentType,
    long Size) : ICommand<Result<FileUploadUrl>>;
