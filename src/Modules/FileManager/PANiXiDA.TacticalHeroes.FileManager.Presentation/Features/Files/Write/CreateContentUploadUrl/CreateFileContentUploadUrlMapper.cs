using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Models;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreateContentUploadUrl;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateContentUploadUrl;

[Mapper]
internal static partial class CreateFileContentUploadUrlMapper
{
    internal static partial CreateFileContentUploadUrlCommand ToCommand(
        CreateFileContentUploadUrlRequest request, Guid id);

    [MapNestedProperties(nameof(FileUploadUrl.Upload))]
    internal static partial CreateFileContentUploadUrlResponse ToResponse(FileUploadUrl upload);
}
