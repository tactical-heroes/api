using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

[Mapper(IncludedConstructors = MemberVisibility.All)]
internal static partial class GetFolderContentsMapper
{
    [MapPropertyFromSource(nameof(GetFolderContentsQuery.Id))]
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    internal static partial GetFolderContentsQuery ToQuery(
        Guid id,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters);

    internal static GetFolderContentsResponse ToResponse(GetFolderContentsReadModel readModel)
    {
        var page = readModel.Contents;
        var contents = new FolderContentsPageResponse(
            Folders: [.. page.Items.Where(item => item.IsFolder).Select(ToFolderEntry)],
            Files: [.. page.Items.Where(item => !item.IsFolder).Select(ToFileEntry)],
            PageNumber: page.PageNumber,
            PageSize: page.PageSize,
            TotalCount: page.TotalCount,
            TotalPages: page.TotalPages,
            HasPreviousPage: page.HasPreviousPage,
            HasNextPage: page.HasNextPage);

        return new GetFolderContentsResponse(ToFolderContext(readModel.Folder), contents);
    }

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial FolderContextResponse ToFolderContext(FolderContextReadModel folder);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial FolderEntryResponse ToFolderEntry(FolderContentItemReadModel item);

    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    private static partial FileEntryResponse ToFileEntry(FolderContentItemReadModel item);
}
