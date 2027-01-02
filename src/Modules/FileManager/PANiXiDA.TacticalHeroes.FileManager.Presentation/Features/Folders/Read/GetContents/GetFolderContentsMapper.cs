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

    internal static GetFolderContentsResponse ToResponse(GetFolderContentsReadModel model)
    {
        var items = model.Contents.Items.Select(item => ToResponse(item.Data, item.Actions));
        return new GetFolderContentsResponse(
            Breadcrumbs: [.. model.Breadcrumbs.Select(ToBreadcrumb)],
            Contents: PaginationResult<FolderContentItemResponse>.Create(
                items: items,
                pageNumber: model.Contents.PageNumber,
                pageSize: model.Contents.PageSize,
                totalCount: model.Contents.TotalCount),
            Actions: model.Actions);
    }

    [MapperIgnoreSource(nameof(FolderContentItemReadModel.Status))]
    [MapperIgnoreSource(nameof(FolderContentItemReadModel.VersionId))]
    [MapperIgnoreSource(nameof(FolderContentItemReadModel.HasContents))]
    private static partial FolderContentItemResponse ToResponse(
        FolderContentItemReadModel item, IReadOnlyList<FileManagerAction> actions);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial FolderBreadcrumbResponse ToBreadcrumb(FolderBreadcrumbReadModel breadcrumb);

    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    private static partial FolderContentsFilter ToFilter(GetFolderContentsRequest request);
}
