using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.Create;

internal sealed record CreateFileRequest(
    [FromForm] IFormFile File,
    [FromForm] FileType Type,
    [FromForm] Guid? UserId = null,
    [FromForm] Guid? FolderId = null);
