using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetList;

[Mapper(IncludedConstructors = MemberVisibility.All)]
[UseStaticMapper(typeof(FileTypeCodeMapper))]
internal static partial class GetFoldersMapper
{
    [MapPropertyFromSource(nameof(GetFoldersQuery.Filter))]
    internal static partial GetFoldersQuery ToQuery(
        GetFoldersRequest request,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters);

    [MapNestedProperties(nameof(GetFoldersReadModel.Page))]
    internal static partial GetFoldersResponse ToResponse(GetFoldersReadModel page);

    [MapNestedProperties(nameof(WithActions<FolderListItemReadModel>.Data))]
    private static partial FolderListItemResponse ToItemResponse(WithActions<FolderListItemReadModel> item);
}
