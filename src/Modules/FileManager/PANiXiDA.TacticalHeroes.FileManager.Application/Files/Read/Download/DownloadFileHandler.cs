using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.Download;

public sealed class DownloadFileHandler(FileDownloadService fileDownloadService)
    : IQueryHandler<DownloadFileQuery, Result<FileDownloadReadModel>>, IRequireAuthorization
{
    public Task<Result<FileDownloadReadModel>> HandleAsync(DownloadFileQuery query, CancellationToken cancellationToken)
    {
        return fileDownloadService.DownloadAsync(query.Id, cancellationToken);
    }
}
