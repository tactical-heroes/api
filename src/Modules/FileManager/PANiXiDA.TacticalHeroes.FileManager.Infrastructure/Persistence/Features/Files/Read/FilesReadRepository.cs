using Microsoft.EntityFrameworkCore;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDetails;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetList;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.Common;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.GetDetails;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.GetList;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read;

public sealed class FilesReadRepository(FileManagerReadDbContext dbContext)
    :
        EfReadRepository<FileManagerReadDbContext, Guid, FileReadDbModel>(dbContext),
        IFilesReadRepository
{
    public Task<PaginationResult<FileListItemReadModel>> GetPageAsync(
        FilesFilter filter,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken)
    {
        var query = ApplyFilter(
            query: Query,
            filter: filter);

        return GetPagedResultAsync<FileListItemReadModel, FileListItemReadModelMapper, FileListItemReadModelSorting>(
            query: query,
            paginationParameters: paginationParameters,
            sortingParameters: sortingParameters,
            cancellationToken: cancellationToken);
    }

    public Task<FileDetailsReadModel?> GetDetailsByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return GetByIdAsync<FileDetailsReadModel, FileDetailsReadModelMapper>(id, cancellationToken);
    }

    public Task<FileVersionReadModel?> GetReadyVersionAsync(
        Guid id,
        string storageKey,
        CancellationToken cancellationToken)
    {
        var query = Query.Where(file =>
            file.Id == id
            && file.StorageKey == storageKey
            && file.Status == FileStatus.Ready.Name
            && file.VersionId != null);

        return FileVersionReadModelMapper.ProjectTo(query).SingleOrDefaultAsync(cancellationToken);
    }

    private static IQueryable<FileReadDbModel> ApplyFilter(
        IQueryable<FileReadDbModel> query,
        FilesFilter filter)
    {
        if (filter.UserId is { } userId)
        {
            query = query.Where(file => file.Type != FileType.Personal.Name || file.UserId == userId);
        }

        if (filter.Type is { } type)
        {
            query = query.Where(file => file.Type == type.Trim());
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            query = query.Where(file => EF.Functions.ILike(
                matchExpression: file.Name,
                pattern: $"%{filter.Search.Trim()}%"));
        }

        return query;
    }
}
