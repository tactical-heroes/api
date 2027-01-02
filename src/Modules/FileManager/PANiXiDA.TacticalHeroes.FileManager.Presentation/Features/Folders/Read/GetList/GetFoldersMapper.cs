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

    internal static GetFoldersResponse ToResponse(
        GetFoldersReadModel model,
        FileManagerActions actions)
    {
        var page = model.Page;
        var items = page.Items.Select(item => ToResponse(item, actions));
        return new GetFoldersResponse(
            Items: [.. items],
            PageNumber: page.PageNumber,
            PageSize: page.PageSize,
            TotalCount: page.TotalCount,
            TotalPages: page.TotalPages,
            HasPreviousPage: page.HasPreviousPage,
            HasNextPage: page.HasNextPage,
            Actions: model.CreateTypeOptions.Count > 0 ? [FileManagerAction.CreateFolder] : [],
            TypeOptions: FileTypeOptionMapper.ToResponse(model.CreateTypeOptions));
    }

    private static FolderListItemResponse ToResponse(FolderListItemReadModel item, FileManagerActions actions)
    {
        var available = actions.ForFolder(
            type: item.AllowedFileType,
            userId: item.UserId,
            hasContents: item.HasContents);
        return ToResponse(item, available);
    }

    [MapperIgnoreSource(nameof(FolderListItemReadModel.UserId))]
    [MapperIgnoreSource(nameof(FolderListItemReadModel.HasContents))]
    private static partial FolderListItemResponse ToResponse(
        FolderListItemReadModel item, IReadOnlyList<FileManagerAction> actions);
}
