using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDetails;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.GetDetails;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal sealed partial class FileDetailsReadModelMapper
    : IReadModelMapper<Guid, FileReadDbModel, FileDetailsReadModel>
{
    public static partial IQueryable<FileDetailsReadModel> ProjectTo(
        IQueryable<FileReadDbModel> query);

    [MapPropertyFromSource(nameof(FileDetailsReadModel.HasActiveVersion), Use = nameof(HasActiveVersion))]
    private static partial FileDetailsReadModel ToReadModel(FileReadDbModel file);

    [UserMapping(Default = false)]
    private static bool HasActiveVersion(FileReadDbModel file) => file.VersionId != null;
}
