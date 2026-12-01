using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Models;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreatePersonalUploadUrl;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreatePersonalUploadUrl;

[Mapper]
internal static partial class CreatePersonalFileUploadUrlMapper
{
    internal static partial CreatePersonalFileUploadUrlCommand ToCommand(CreatePersonalFileUploadUrlRequest request);

    [MapNestedProperties(nameof(FileUploadUrl.Upload))]
    internal static partial CreatePersonalFileUploadUrlResponse ToResponse(FileUploadUrl upload);
}
