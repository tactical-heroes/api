using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreatePersonal;

internal sealed record CreatePersonalFileRequest(
    [FromForm] IFormFile File,
    [FromForm] Guid? FolderId = null);
