using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetList;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetList;

[Mapper(IncludedConstructors = MemberVisibility.All)]
[UseStaticMapper(typeof(FileTypeCodeMapper))]
internal static partial class GetFilesMapper
{
    [MapPropertyFromSource(nameof(GetFilesQuery.Filter))]
    internal static partial GetFilesQuery ToQuery(
        GetFilesRequest request,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters);

    [MapNestedProperties(nameof(GetFilesReadModel.Page))]
    internal static partial PaginationResult<FileListItemResponse> ToResponse(GetFilesReadModel page);

    [MapNestedProperties(nameof(WithActions<FileListItemReadModel>.Data))]
    private static partial FileListItemResponse ToItemResponse(WithActions<FileListItemReadModel> item);
}
