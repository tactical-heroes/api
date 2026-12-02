using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Storage.Models;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDownloadUrl;

public sealed class GetFileDownloadUrlHandler(FileDownloadService fileDownloadService)
    : IQueryHandler<GetFileDownloadUrlQuery, Result<PresignedDownloadUrl>>, IRequireAuthorization
{
    public Task<Result<PresignedDownloadUrl>> HandleAsync(
        GetFileDownloadUrlQuery query,
        CancellationToken cancellationToken)
    {
        return fileDownloadService.GetUrlAsync(query.Id, cancellationToken);
    }
}
