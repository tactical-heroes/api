namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDownloadUrl;

internal sealed record GetFileDownloadUrlResponse(
    string Url,
    DateTimeOffset ExpiresAt);
