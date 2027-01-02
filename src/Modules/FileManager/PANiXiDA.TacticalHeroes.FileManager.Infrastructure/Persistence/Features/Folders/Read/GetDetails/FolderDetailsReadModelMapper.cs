using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetDetails;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal sealed partial class FolderDetailsReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderDetailsReadModel>
{
    public static partial IQueryable<FolderDetailsReadModel> ProjectTo(IQueryable<FolderReadDbModel> query);

    [MapProperty(
        [nameof(FolderReadDbModel.Parent), nameof(FolderReadDbModel.Name)],
        nameof(FolderDetailsReadModel.ParentName))]
    [MapProperty(
        nameof(FolderReadDbModel.AllowedFileType),
        nameof(FolderDetailsReadModel.AllowedFileTypeDisplayName),
        Use = nameof(ToAllowedFileTypeDisplayName))]
    [MapPropertyFromSource(nameof(FolderDetailsReadModel.HasContents), Use = nameof(HasContents))]
    private static partial FolderDetailsReadModel ToReadModel(FolderReadDbModel folder);

    [UserMapping(Default = false)]
    private static string ToAllowedFileTypeDisplayName(FileType type) =>
        type.ToDomain().DisplayName;

    [UserMapping(Default = false)]
    private static bool HasContents(FolderReadDbModel folder) => folder.Children.Count > 0 || folder.Files.Count > 0;
}
