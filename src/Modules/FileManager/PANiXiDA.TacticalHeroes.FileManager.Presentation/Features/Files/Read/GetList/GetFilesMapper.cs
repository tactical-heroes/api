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

    internal static PaginationResult<FileListItemResponse> ToResponse(
        PaginationResult<FileListItemReadModel> page,
        FileManagerActions actions)
    {
        var items = page.Items.Select(item => ToResponse(item, actions));

        return PaginationResult<FileListItemResponse>.Create(
            items: items,
            pageNumber: page.PageNumber,
            pageSize: page.PageSize,
            totalCount: page.TotalCount);
    }

    private static FileListItemResponse ToResponse(FileListItemReadModel item, FileManagerActions actions)
    {
        var available = actions.ForFile(
            type: item.Type,
            userId: item.UserId,
            status: item.Status,
            contentType: item.ContentType,
            size: item.Size,
            hasActiveVersion: item.HasActiveVersion);
        return ToResponse(item, available);
    }

    [MapperIgnoreSource(nameof(FileListItemReadModel.UserId))]
    [MapperIgnoreSource(nameof(FileListItemReadModel.HasActiveVersion))]
    private static partial FileListItemResponse ToResponse(
        FileListItemReadModel item, IReadOnlyList<FileManagerAction> actions);
}
