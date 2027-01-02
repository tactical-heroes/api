using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

[Mapper]
internal static partial class FileTypeOptionMapper
{
    internal static partial IReadOnlyList<FileTypeOptionResponse> ToResponse(IReadOnlyList<FileTypeOption> options);

    [MapProperty(nameof(FileTypeOption.Type), nameof(FileTypeOptionResponse.Code))]
    private static partial FileTypeOptionResponse ToResponse(FileTypeOption option);
}
