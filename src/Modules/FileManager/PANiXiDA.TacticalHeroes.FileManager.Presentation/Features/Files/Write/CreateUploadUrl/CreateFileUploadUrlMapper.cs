using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Models;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreateUploadUrl;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateUploadUrl;

[Mapper]
[UseStaticMapper(typeof(FileTypeCodeMapper))]
internal static partial class CreateFileUploadUrlMapper
{
    internal static partial CreateFileUploadUrlCommand ToCommand(CreateFileUploadUrlRequest request);

    [MapNestedProperties(nameof(FileUploadUrl.Upload))]
    internal static partial CreateFileUploadUrlResponse ToResponse(FileUploadUrl upload);
}
