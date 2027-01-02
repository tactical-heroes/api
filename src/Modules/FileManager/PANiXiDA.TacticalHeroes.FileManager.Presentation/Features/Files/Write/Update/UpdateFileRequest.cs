using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.Update;

internal sealed record UpdateFileRequest(
    string Name,
    FileType Type,
    Guid? UserId = null,
    Guid? FolderId = null);
