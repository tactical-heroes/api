using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;

internal sealed class FolderContentItemReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderContentItemReadModel>
{
    public static IQueryable<FolderContentItemReadModel> ProjectTo(IQueryable<FolderReadDbModel> query)
    {
        return query.Select(folder => new FolderContentItemReadModel
        {
            Id = folder.Id,
            Name = folder.Name,
            Kind = "Folder",
            Type = folder.AllowedFileType,
            Status = null,
            ContentType = null,
            Size = null
        });
    }

    public static IQueryable<FolderContentItemReadModel> ProjectTo(IQueryable<FileReadDbModel> query)
    {
        return query.Select(file => new FolderContentItemReadModel
        {
            Id = file.Id,
            Name = file.Name,
            Kind = "File",
            Type = file.Type,
            Status = file.Status,
            ContentType = file.ContentType,
            Size = file.Size
        });
    }
}
