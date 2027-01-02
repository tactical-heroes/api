using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.Common;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal sealed partial class FileVersionReadModelMapper
    : IReadModelMapper<Guid, FileReadDbModel, FileVersionReadModel>
{
    public static partial IQueryable<FileVersionReadModel> ProjectTo(
        IQueryable<FileReadDbModel> query);

    [MapProperty(
        nameof(FileReadDbModel.VersionId),
        nameof(FileVersionReadModel.VersionId),
        SuppressNullMismatchDiagnostic = true)]
    private static partial FileVersionReadModel ToReadModel(FileReadDbModel file);
}
