using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;

internal sealed class FolderBreadcrumbReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderBreadcrumbReadModel>
{
    public static IQueryable<FolderBreadcrumbReadModel> ProjectTo(IQueryable<FolderReadDbModel> query)
    {
        return query.Select(folder => new FolderBreadcrumbReadModel(
            folder.Id, folder.Name, folder.ParentId, folder.AllowedFileType, folder.UserId, 0));
    }

    public static IQueryable<FolderBreadcrumbReadModel> ProjectTo(
        IQueryable<FolderReadDbModel> folders,
        IQueryable<FolderHierarchyLevel> hierarchy)
    {
        return folders.Join(
            hierarchy,
            folder => folder.Id,
            level => level.Id,
            (folder, level) => new FolderBreadcrumbReadModel(
                folder.Id, folder.Name, folder.ParentId, folder.AllowedFileType, folder.UserId, level.Depth));
    }
}