using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetRootContents;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Common.Responses;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetRootContents;

[Mapper(IncludedConstructors = MemberVisibility.All)]
internal static partial class GetRootFolderContentsMapper
{
    [MapPropertyFromSource(nameof(GetRootFolderContentsQuery.PaginationParameters))]
    [MapperRequiredMapping(RequiredMappingStrategy.Target)]
    internal static partial GetRootFolderContentsQuery ToQuery(
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters);

    internal static GetRootFolderContentsResponse ToResponse(PaginationResult<FolderContentItemReadModel> page)
    {
        return new GetRootFolderContentsResponse(Folder: null, Contents: ToContents(page));
    }

    private static partial PaginationResult<FolderContentItemResponse> ToContents(
        PaginationResult<FolderContentItemReadModel> page);
}
