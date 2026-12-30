using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetDetails;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetList;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetSelectOptions;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read;

public sealed class FoldersReadRepository(FileManagerReadDbContext dbContext)
    :
        EfReadRepository<FileManagerReadDbContext, Guid, FolderReadDbModel>(dbContext),
        IFoldersReadRepository
{
    private readonly DatabaseFacade _database = dbContext.Database;
    private readonly IQueryable<FileReadDbModel> _files = dbContext.Set<FileReadDbModel>().AsNoTracking();

    public Task<List<FolderSelectOptionReadModel>> GetSelectOptionsAsync(
        FoldersFilter filter,
        LimitParameters limit,
        CancellationToken cancellationToken)
    {
        var query = ApplyFilter(Query, filter);
        var options = FolderSelectOptionReadModelMapper.ProjectTo(query);

        return FolderSelectOptionReadModelSorting.ApplySorting(options, SortingParameters.None)
            .Take(limit.Limit)
            .ToListAsync(cancellationToken);
    }

    public Task<PaginationResult<FolderListItemReadModel>> GetPageAsync(
        FoldersFilter filter,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken)
    {
        var query = ApplyFilter(
            query: Query,
            filter: filter);

        return GetPagedResultAsync<
            FolderListItemReadModel,
            FolderListItemReadModelMapper,
            FolderListItemReadModelSorting>(
                query: query,
                paginationParameters: paginationParameters,
                sortingParameters: sortingParameters,
                cancellationToken: cancellationToken);
    }

    public Task<PaginationResult<FolderContentItemReadModel>> GetContentsPageAsync(
        FolderContentsFilter filter,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken)
    {
        var folderId = filter.FolderId;
        var types = filter.AllowedFileTypes ?? [];
        var ownerId = filter.UserId;
        var personalType = FileType.Personal.Name;
        var folders = Query.Where(folder => folder.ParentId == folderId);
        var files = _files.Where(file => file.FolderId == folderId);
        var parent = Query.Where(folder => folder.Id == folderId && folder.UserId == ownerId);

        var query = FolderContentItemReadModelMapper.ProjectTo(folders, files)
            .Where(item => types.Contains(item.Type))
            .Where(item => folderId == null
                ? ownerId == null || item.Type != personalType || item.UserId == ownerId
                : item.UserId == ownerId && parent.Any(folder => folder.AllowedFileType == item.Type));

        return GetPagedResultAsync<FolderContentItemReadModel, FolderContentItemReadModelSorting>(
            query: query,
            paginationParameters: paginationParameters,
            sortingParameters: FolderContentItemReadModelSorting.WithFoldersFirst(sortingParameters),
            cancellationToken: cancellationToken);
    }

    public Task<FolderDetailsReadModel?> GetDetailsByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return GetByIdAsync<FolderDetailsReadModel, FolderDetailsReadModelMapper>(id, cancellationToken);
    }

    public Task<List<FolderBreadcrumbReadModel>> GetBreadcrumbsAsync(Guid id, CancellationToken cancellationToken)
    {
        var breadcrumbs = FolderBreadcrumbReadModelMapper.ProjectTo(Query, GetHierarchy(id));

        return FolderBreadcrumbReadModelSorting.ApplySorting(breadcrumbs, SortingParameters.None)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> HasAncestorAsync(Guid id, Guid ancestorId, CancellationToken cancellationToken)
    {
        return GetHierarchy(id).AnyAsync(level => level.Depth > 0 && level.Id == ancestorId, cancellationToken);
    }

    public Task<bool> HasContentsAsync(Guid id, CancellationToken cancellationToken)
    {
        return Query
            .Where(folder => folder.Id == id)
            .AnyAsync(folder => folder.Children.Any() || folder.Files.Any(), cancellationToken);
    }

    public Task<List<Guid>> GetDeletedIdsWithActiveContentsAsync(CancellationToken cancellationToken)
    {
        return Query
            .IgnoreQueryFilters()
            .Where(folder => folder.DeletedAt != null
                && (folder.Children.Any(child => child.DeletedAt == null)
                    || folder.Files.Any(file => file.DeletedAt == null && file.Status != FileStatus.Deleting.Name)))
            .Select(folder => folder.Id)
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<FolderReadDbModel> ApplyFilter(
        IQueryable<FolderReadDbModel> query,
        FoldersFilter filter)
    {
        if (filter.UserId is { } userId)
        {
            query = query.Where(folder => folder.AllowedFileType != FileType.Personal.Name || folder.UserId == userId);
        }

        if (filter.AllowedFileType is { } type)
        {
            query = query.Where(folder => folder.AllowedFileType == type.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            query = query.Where(folder => EF.Functions.ILike(
                matchExpression: folder.Name,
                pattern: $"%{filter.Search.Trim()}%"));
        }

        return query;
    }

    private IQueryable<FolderHierarchyLevel> GetHierarchy(Guid id)
    {
        return _database.SqlQuery<FolderHierarchyLevel>(
            $"""
            WITH RECURSIVE hierarchy AS (
                SELECT id, parent_id, 0 AS depth
                FROM file_manager.folders
                WHERE id = {id}
                UNION ALL
                SELECT parent.id, parent.parent_id, child.depth + 1
                FROM file_manager.folders AS parent
                JOIN hierarchy AS child ON parent.id = child.parent_id
            ) CYCLE id SET is_cycle USING path
            SELECT id, depth FROM hierarchy WHERE NOT is_cycle
            """);
    }
}
