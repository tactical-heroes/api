using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetSelectOptions;

internal sealed partial class FolderSelectOptionReadModelSorting
    : IReadModelSorting<FolderSelectOptionReadModel>
{
    public static SortingParameters DefaultSorting { get; } =
        SortingParameters.Of(
            new SortField(nameof(FolderSelectOptionReadModel.Name)),
            new SortField(nameof(FolderSelectOptionReadModel.Id), SortDirection.Desc));
}
