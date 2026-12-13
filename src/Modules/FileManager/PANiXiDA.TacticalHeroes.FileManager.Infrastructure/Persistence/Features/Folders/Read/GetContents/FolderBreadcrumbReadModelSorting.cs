using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;

internal sealed partial class FolderBreadcrumbReadModelSorting : IReadModelSorting<FolderBreadcrumbReadModel>
{
    public static SortingParameters DefaultSorting { get; } =
        SortingParameters.Descending(nameof(FolderBreadcrumbReadModel.Depth));
}
