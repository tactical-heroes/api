using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal sealed partial class FolderScopeReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderScopeReadModel>
{
    public static partial IQueryable<FolderScopeReadModel> ProjectTo(IQueryable<FolderReadDbModel> query);

    [MapPropertyFromSource(nameof(FolderScopeReadModel.Folder), Use = nameof(ToFolderContext))]
    private static partial FolderScopeReadModel ToReadModel(FolderReadDbModel folder);

    [MapProperty(
        [nameof(FolderReadDbModel.Parent), nameof(FolderReadDbModel.Name)],
        nameof(FolderContextReadModel.ParentName))]
    private static partial FolderContextReadModel ToFolderContext(FolderReadDbModel folder);
}
