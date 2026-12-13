using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.Common;

internal sealed class FileVersionReadModelMapper : IReadModelMapper<Guid, FileReadDbModel, FileVersionReadModel>
{
    public static IQueryable<FileVersionReadModel> ProjectTo(IQueryable<FileReadDbModel> query)
    {
        return query
            .Where(file => file.VersionId != null)
            .Select(file => new FileVersionReadModel(file.VersionId!));
    }
}
