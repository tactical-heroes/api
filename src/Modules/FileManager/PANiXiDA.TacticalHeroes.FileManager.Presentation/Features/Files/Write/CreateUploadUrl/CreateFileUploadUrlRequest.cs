namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateUploadUrl;

internal sealed record CreateFileUploadUrlRequest(
    string Name,
    string Type,
    string ContentType,
    long Size,
    Guid? UserId = null,
    Guid? FolderId = null);
