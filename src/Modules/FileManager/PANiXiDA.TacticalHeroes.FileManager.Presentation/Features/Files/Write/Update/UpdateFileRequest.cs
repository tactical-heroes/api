namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.Update;

internal sealed record UpdateFileRequest(
    string Name,
    string Type,
    Guid? UserId = null,
    Guid? FolderId = null);
