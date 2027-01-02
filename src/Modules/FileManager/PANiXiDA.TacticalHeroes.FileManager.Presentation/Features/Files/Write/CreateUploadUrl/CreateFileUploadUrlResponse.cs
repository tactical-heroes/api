namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateUploadUrl;

internal sealed record CreateFileUploadUrlResponse(
    Guid Id,
    string Url,
    DateTimeOffset ExpiresAt,
    IReadOnlyDictionary<string, string> RequiredHeaders);
