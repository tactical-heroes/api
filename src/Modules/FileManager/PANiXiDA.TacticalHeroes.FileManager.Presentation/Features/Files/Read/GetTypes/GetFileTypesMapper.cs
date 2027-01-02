using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetTypes;

[Mapper]
internal static partial class GetFileTypesMapper
{
    internal static GetFileTypesQuery ToQuery() => new();

    internal static partial IReadOnlyList<FileTypeResponse> ToResponse(IReadOnlyList<FileTypeReadModel> types);
}
