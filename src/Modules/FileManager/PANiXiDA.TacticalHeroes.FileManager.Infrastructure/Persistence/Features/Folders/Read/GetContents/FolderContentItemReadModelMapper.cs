using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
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
            .Select(
                folder => new
                {
                    folder.Id,
                    folder.Name,
                    IsFolder = true,
                    Type = folder.AllowedFileType,
                    ContentType = (string?)null,
                    Size = (long?)null
                });
        var files = query
            .SelectMany(parent => parent.Files.Where(file =>
                file.Type == parent.AllowedFileType && file.UserId == parent.UserId))
            .Select(
                file => new
                {
                    file.Id,
                    file.Name,
                    IsFolder = false,
                    file.Type,
                    file.ContentType,
                    file.Size
                });

        return folders.Concat(files)
            .Select(item => new FolderContentItemReadModel(
                Id: item.Id,
                Name: item.Name,
                IsFolder: item.IsFolder,
                Type: item.Type,
                TypeDisplayName: FileType.FromName(name: item.Type).DisplayName,
                ContentType: item.ContentType,
                Size: item.Size));
    }
}
