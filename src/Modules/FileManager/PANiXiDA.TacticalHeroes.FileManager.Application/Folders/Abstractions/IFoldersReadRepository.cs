using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;

public interface IFoldersReadRepository : IReadRepository<Guid>
{
    Task<PaginationResult<FolderListItemReadModel>> GetPageAsync(
        FoldersFilter filter,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken);

    Task<PaginationResult<FolderContentItemReadModel>> GetContentsPageAsync(
        Guid id,
        string allowedFileType,
        Guid? userId,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken);

    Task<PaginationResult<FolderContentItemReadModel>> GetRootContentsPageAsync(
        RootFolderContentsFilter filter,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken);

    Task<FolderDetailsReadModel?> GetDetailsByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> HasAncestorAsync(Guid id, Guid ancestorId, CancellationToken cancellationToken);
    Task<bool> HasContentsAsync(Guid id, CancellationToken cancellationToken);
    Task<List<Guid>> GetDeletedIdsWithActiveContentsAsync(CancellationToken cancellationToken);
}
