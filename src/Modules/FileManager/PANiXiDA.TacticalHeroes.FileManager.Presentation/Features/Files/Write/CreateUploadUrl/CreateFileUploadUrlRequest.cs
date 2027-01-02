using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateUploadUrl;

internal sealed record CreateFileUploadUrlRequest(
    string Name,
    FileType Type,
    string ContentType,
    long Size,
    Guid? UserId = null,
    Guid? FolderId = null);
