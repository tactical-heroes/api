using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;

internal sealed class FolderBreadcrumbReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderBreadcrumbReadModel>
{
    public static IQueryable<FolderBreadcrumbReadModel> ProjectTo(IQueryable<FolderReadDbModel> query)
    {
        return query.Select(folder => new FolderBreadcrumbReadModel(
            Id: folder.Id,
            Name: folder.Name,
            ParentId: folder.ParentId,
            AllowedFileType: folder.AllowedFileType,
            UserId: folder.UserId,
            Depth: 0));
    }

    public static IQueryable<FolderBreadcrumbReadModel> ProjectTo(
        IQueryable<FolderReadDbModel> folders,
        IQueryable<FolderHierarchyLevel> hierarchy)
    {
        return folders.Join(
            inner: hierarchy,
            outerKeySelector: folder => folder.Id,
            innerKeySelector: level => level.Id,
            resultSelector: (folder, level) => new FolderBreadcrumbReadModel(
                Id: folder.Id,
                Name: folder.Name,
                ParentId: folder.ParentId,
                AllowedFileType: folder.AllowedFileType,
                UserId: folder.UserId,
                Depth: level.Depth));
    }
}
