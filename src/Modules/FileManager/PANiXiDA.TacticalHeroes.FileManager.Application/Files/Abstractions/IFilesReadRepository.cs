using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDetails;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetList;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Abstractions;

public interface IFilesReadRepository : IReadRepository<Guid>
{
    Task<PaginationResult<FileListItemReadModel>> GetPageAsync(
        FilesFilter filter,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken);

    Task<FileDetailsReadModel?> GetDetailsByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<FileVersionReadModel?> GetReadyVersionAsync(
        Guid id,
        string storageKey,
        CancellationToken cancellationToken);
}
