using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetSelectOptions;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal sealed partial class FolderSelectOptionReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderSelectOptionReadModel>
{
    public static partial IQueryable<FolderSelectOptionReadModel> ProjectTo(IQueryable<FolderReadDbModel> query);

    [MapProperty(
        [nameof(FolderReadDbModel.Parent), nameof(FolderReadDbModel.Name)],
        nameof(FolderSelectOptionReadModel.ParentName))]
    private static partial FolderSelectOptionReadModel ToReadModel(FolderReadDbModel folder);
}
