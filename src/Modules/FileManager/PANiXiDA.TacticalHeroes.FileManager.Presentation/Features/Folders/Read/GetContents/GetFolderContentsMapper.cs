using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

[Mapper(IncludedConstructors = MemberVisibility.All)]
internal static partial class GetFolderContentsMapper
{
    [MapPropertyFromSource(nameof(GetFolderContentsQuery.Filter))]
    internal static partial GetFolderContentsQuery ToQuery(
        GetFolderContentsRequest request,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters);

    internal static partial GetFolderContentsResponse ToResponse(GetFolderContentsReadModel readModel);
}
