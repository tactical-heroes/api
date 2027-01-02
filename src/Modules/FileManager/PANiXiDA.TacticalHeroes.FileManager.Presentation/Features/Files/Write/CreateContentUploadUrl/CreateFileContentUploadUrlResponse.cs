namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateContentUploadUrl;

internal sealed record CreateFileContentUploadUrlResponse(
    Guid Id,
    string Url,
    DateTimeOffset ExpiresAt,
    IReadOnlyDictionary<string, string> RequiredHeaders);
