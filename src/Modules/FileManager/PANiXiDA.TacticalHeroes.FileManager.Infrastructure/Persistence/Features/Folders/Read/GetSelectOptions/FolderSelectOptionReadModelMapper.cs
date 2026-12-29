using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetSelectOptions;

internal sealed class FolderSelectOptionReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderSelectOptionReadModel>
{
    public static IQueryable<FolderSelectOptionReadModel> ProjectTo(IQueryable<FolderReadDbModel> query)
    {
        return query.Select(folder => new FolderSelectOptionReadModel(
            Id: folder.Id,
            Name: folder.Parent == null ? folder.Name : folder.Parent.Name + " / " + folder.Name));
    }
}
