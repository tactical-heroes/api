using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetList;

public sealed class GetFilesHandler(
    IFilesReadRepository filesReadRepository,
    FileAccessPolicy fileAccessPolicy,
    FileManagerActions fileManagerActions)
    : IQueryHandler<GetFilesQuery, Result<GetFilesReadModel>>, IRequireAuthorization
{
    public async Task<Result<GetFilesReadModel>> HandleAsync(
        GetFilesQuery query,
        CancellationToken cancellationToken)
    {
        var filter = fileAccessPolicy.ApplyReadRestrictions(query.Filter);
        if (filter.IsFailure)
        {
            return Result.Failure<GetFilesReadModel>(filter.Errors);
        }

        var files = await filesReadRepository.GetPageAsync(
            filter: filter.Value,
            paginationParameters: query.PaginationParameters,
            sortingParameters: query.SortingParameters,
            cancellationToken: cancellationToken);

        var page = WithActions<FileListItemReadModel>.FromPage(
            files,
            file => fileManagerActions.ForFile(
                type: file.Type,
                userId: file.UserId,
                status: file.Status,
                contentType: file.ContentType,
                size: file.Size,
                versionId: file.VersionId));

        return Result.Success(new GetFilesReadModel(page));
    }
}
