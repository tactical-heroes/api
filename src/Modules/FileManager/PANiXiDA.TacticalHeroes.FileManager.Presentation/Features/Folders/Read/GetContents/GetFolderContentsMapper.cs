using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

[Mapper(IncludedConstructors = MemberVisibility.All)]
internal static partial class GetFolderContentsMapper
{
    [MapPropertyFromSource(nameof(GetFolderContentsQuery.Filter), Use = nameof(ToFilter))]
    internal static partial GetFolderContentsQuery ToQuery(
        GetFolderContentsRequest request,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters);

    internal static partial GetFolderContentsResponse ToResponse(GetFolderContentsReadModel readModel);

    [MapNestedProperties(nameof(WithActions<FolderContentItemReadModel>.Data))]
    private static partial FolderContentItemResponse ToItemResponse(WithActions<FolderContentItemReadModel> item);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial FolderBreadcrumbResponse ToBreadcrumb(FolderBreadcrumbReadModel breadcrumb);

    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    private static partial FolderContentsFilter ToFilter(GetFolderContentsRequest request);
}
