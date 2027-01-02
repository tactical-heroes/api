using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;

public interface IFoldersReadRepository : IReadRepository<Guid>
{
    Task<List<FolderSelectOptionReadModel>> GetSelectOptionsAsync(
        FoldersFilter filter,
        LimitParameters limit,
        CancellationToken cancellationToken);

    Task<PaginationResult<FolderListItemReadModel>> GetPageAsync(
        FoldersFilter filter,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken);

    Task<PaginationResult<FolderContentItemReadModel>> GetContentsPageAsync(
        FolderContentsFilter filter,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken);

    Task<FolderDetailsReadModel?> GetDetailsByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<List<FolderBreadcrumbReadModel>> GetBreadcrumbsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> HasAncestorAsync(Guid id, Guid ancestorId, CancellationToken cancellationToken);
    Task<bool> HasContentsAsync(Guid id, CancellationToken cancellationToken);
    Task<List<Guid>> GetDeletedIdsWithActiveContentsAsync(CancellationToken cancellationToken);
}
