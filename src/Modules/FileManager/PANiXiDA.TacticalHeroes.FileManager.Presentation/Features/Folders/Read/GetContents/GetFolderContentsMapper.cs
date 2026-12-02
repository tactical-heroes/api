using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

[Mapper(IncludedConstructors = MemberVisibility.All)]
internal static partial class GetFolderContentsMapper
{
    internal static GetFolderContentsQuery ToQuery(
        Guid id,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters)
    {
        return new GetFolderContentsQuery(
            Id: id,
            PaginationParameters: paginationParameters,
            SortingParameters: sortingParameters);
    }

    internal static partial PaginationResult<FolderContentItemResponse> ToResponse(
        PaginationResult<FolderContentItemReadModel> page);
}
