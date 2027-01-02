using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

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

    internal static GetFolderContentsResponse ToResponse(GetFolderContentsReadModel model, FileManagerActions actions)
    {
        var parent = model.Breadcrumbs.LastOrDefault();
        var options = actions.GetCreateOptions(parent?.AllowedFileType, parent?.UserId);
        var items = model.Contents.Items.Select(item => ToResponse(item, GetItemActions(item, actions)));
        return new GetFolderContentsResponse(
            Breadcrumbs: [.. model.Breadcrumbs.Select(ToBreadcrumb)],
            Contents: PaginationResult<FolderContentItemResponse>.Create(
                items: items,
                pageNumber: model.Contents.PageNumber,
                pageSize: model.Contents.PageSize,
                totalCount: model.Contents.TotalCount),
            Actions: options.Count > 0 ? [FileManagerAction.CreateFolder, FileManagerAction.UploadFile] : [],
            TypeOptions: FileTypeOptionMapper.ToResponse(options));
    }

    private static IReadOnlyList<FileManagerAction> GetItemActions(
        FolderContentItemReadModel item,
        FileManagerActions actions)
    {
        return item.Status is { } status
            ? actions.ForFile(
                type: item.Type,
                userId: item.UserId,
                status: status,
                contentType: item.ContentType,
                size: item.Size,
                hasActiveVersion: item.HasActiveVersion)
            : actions.ForFolder(type: item.Type, userId: item.UserId, hasContents: item.HasContents);
    }

    [MapperIgnoreSource(nameof(FolderContentItemReadModel.Status))]
    [MapperIgnoreSource(nameof(FolderContentItemReadModel.HasActiveVersion))]
    [MapperIgnoreSource(nameof(FolderContentItemReadModel.HasContents))]
    private static partial FolderContentItemResponse ToResponse(
        FolderContentItemReadModel item, IReadOnlyList<FileManagerAction> actions);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial FolderBreadcrumbResponse ToBreadcrumb(FolderBreadcrumbReadModel breadcrumb);

    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    private static partial FolderContentsFilter ToFilter(GetFolderContentsRequest request);
}
