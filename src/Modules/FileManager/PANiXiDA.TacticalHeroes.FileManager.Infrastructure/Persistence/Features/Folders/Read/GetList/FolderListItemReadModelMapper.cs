using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetList;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal sealed partial class FolderListItemReadModelMapper
    : IReadModelMapper<Guid, FolderReadDbModel, FolderListItemReadModel>
{
    public static partial IQueryable<FolderListItemReadModel> ProjectTo(IQueryable<FolderReadDbModel> query);

    [MapProperty(
        [nameof(FolderReadDbModel.Parent), nameof(FolderReadDbModel.Name)],
        nameof(FolderListItemReadModel.ParentName))]
    [MapProperty(
        nameof(FolderReadDbModel.AllowedFileType),
        nameof(FolderListItemReadModel.AllowedFileTypeDisplayName),
        Use = nameof(ToAllowedFileTypeDisplayName))]
    [MapPropertyFromSource(nameof(FolderListItemReadModel.HasContents), Use = nameof(HasContents))]
    private static partial FolderListItemReadModel ToReadModel(FolderReadDbModel folder);

    [UserMapping(Default = false)]
    private static string ToAllowedFileTypeDisplayName(FileType type) =>
        type.ToDomain().DisplayName;

    [UserMapping(Default = false)]
    private static bool HasContents(FolderReadDbModel folder) => folder.Children.Count > 0 || folder.Files.Count > 0;
}
