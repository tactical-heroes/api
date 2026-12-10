using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;

internal sealed partial class FolderContentItemReadModelSorting : IReadModelSorting<FolderContentItemReadModel>
{
    public static SortingParameters DefaultSorting { get; } = SortingParameters.Of(
        new SortField(nameof(FolderContentItemReadModel.Name)),
        new SortField(nameof(FolderContentItemReadModel.Id), SortDirection.Desc));

    internal static SortingParameters WithFoldersFirst(SortingParameters sortingParameters)
    {
        var foldersFirst = SortingParameters.Descending(nameof(FolderContentItemReadModel.IsFolder));
        return foldersFirst.WithDefault(sortingParameters);
    }
}
