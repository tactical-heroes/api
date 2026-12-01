using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Models;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreateUploadUrl;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateUploadUrl;

[Mapper]
internal static partial class CreateFileUploadUrlMapper
{
    internal static partial CreateFileUploadUrlCommand ToCommand(CreateFileUploadUrlRequest request);

    [MapNestedProperties(nameof(FileUploadUrl.Upload))]
    internal static partial CreateFileUploadUrlResponse ToResponse(FileUploadUrl upload);
}
