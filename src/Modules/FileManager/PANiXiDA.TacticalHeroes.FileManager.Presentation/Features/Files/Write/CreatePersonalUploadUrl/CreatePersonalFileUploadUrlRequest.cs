namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreatePersonalUploadUrl;

internal sealed record CreatePersonalFileUploadUrlRequest(
    string Name,
    string ContentType,
    long Size,
    Guid? FolderId = null);
