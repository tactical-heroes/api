using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;

internal sealed class FolderContentItemReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderContentItemReadModel>
{
    public static IQueryable<FolderContentItemReadModel> ProjectTo(IQueryable<FolderReadDbModel> query)
    {
        var folders = query
            .SelectMany(parent => parent.Children.Where(child =>
                child.AllowedFileType == parent.AllowedFileType && child.UserId == parent.UserId))
            .Select(folder => new FolderContentItemReadModel
            {
                Id = folder.Id,
                Name = folder.Name,
                IsFolder = true,
                Type = folder.AllowedFileType,
                Status = null,
                ContentType = null,
                Size = null
            });
        var files = query
            .SelectMany(parent => parent.Files.Where(file =>
                file.Type == parent.AllowedFileType && file.UserId == parent.UserId))
            .Select(file => new FolderContentItemReadModel
            {
                Id = file.Id,
                Name = file.Name,
                IsFolder = false,
                Type = file.Type,
                Status = file.Status,
                ContentType = file.ContentType,
                Size = file.Size
            });

        return folders.Concat(files);
    }
}
