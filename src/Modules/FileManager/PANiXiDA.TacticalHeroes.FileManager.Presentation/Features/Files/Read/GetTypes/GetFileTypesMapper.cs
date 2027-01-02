using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetTypes;

[Mapper]
internal static partial class GetFileTypesMapper
{
    internal static partial GetFileTypesQuery ToQuery(GetFileTypesRequest request);

    internal static partial IReadOnlyList<FileTypeResponse> ToResponse(IReadOnlyList<FileTypeReadModel> types);

    [MapProperty(nameof(FileTypeReadModel.Type), nameof(FileTypeResponse.Code))]
    private static partial FileTypeResponse ToResponse(FileTypeReadModel option);
}
