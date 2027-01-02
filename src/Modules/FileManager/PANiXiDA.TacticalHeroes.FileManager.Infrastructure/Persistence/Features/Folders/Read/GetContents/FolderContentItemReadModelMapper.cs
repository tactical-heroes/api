using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;

internal sealed class FolderContentItemReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderContentItemReadModel>
{
    public static IQueryable<FolderContentItemReadModel> ProjectTo(IQueryable<FolderReadDbModel> query)
    {
        var folders = query.SelectMany(parent => parent.Children.Where(child =>
            child.AllowedFileType == parent.AllowedFileType && child.UserId == parent.UserId));
        var files = query.SelectMany(parent => parent.Files.Where(file =>
            file.Type == parent.AllowedFileType && file.UserId == parent.UserId));

        return ProjectTo(folders, files);
    }

    public static IQueryable<FolderContentItemReadModel> ProjectTo(
        IQueryable<FolderReadDbModel> folders,
        IQueryable<FileReadDbModel> files)
    {
        var folderItems = folders
            .Select(
                folder => new
                {
                    folder.Id,
                    folder.Name,
                    IsFolder = true,
                    Type = folder.AllowedFileType,
                    folder.UserId,
                    ContentType = (string?)null,
                    Size = (long?)null,
                    Status = (FileStatus?)null,
                    VersionId = (string?)null,
                    HasContents = folder.Children.Any() || folder.Files.Any()
                });
        var fileItems = files
            .Select(
                file => new
                {
                    file.Id,
                    file.Name,
                    IsFolder = false,
                    file.Type,
                    file.UserId,
                    file.ContentType,
                    file.Size,
                    Status = (FileStatus?)file.Status,
                    file.VersionId,
                    HasContents = false
                });

        // Keep files first so EF Core uses the status column's value converter for the union.
        return fileItems.Concat(folderItems)
            .Select(item => new FolderContentItemReadModel(
                Id: item.Id,
                Name: item.Name,
                IsFolder: item.IsFolder,
                Type: item.Type,
                TypeDisplayName: item.Type.ToDomain().DisplayName,
                UserId: item.UserId,
                ContentType: item.ContentType,
                Size: item.Size,
                Status: item.Status,
                VersionId: item.VersionId,
                HasContents: item.HasContents));
    }
}
