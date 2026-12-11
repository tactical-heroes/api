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

    [MapperIgnoreTarget(nameof(FolderContentsFilter.AllowedFileTypes))]
    [MapperIgnoreTarget(nameof(FolderContentsFilter.UserId))]
    private static partial FolderContentsFilter ToFilter(GetFolderContentsRequest request);
}
