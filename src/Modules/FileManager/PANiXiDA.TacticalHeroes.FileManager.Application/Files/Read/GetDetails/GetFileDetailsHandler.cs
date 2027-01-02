using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDetails;

public sealed class GetFileDetailsHandler(
    IFilesReadRepository filesReadRepository,
    FileAccessPolicy fileAccessPolicy,
    FileManagerActions fileManagerActions)
    : IQueryHandler<GetFileDetailsQuery, Result<GetFileDetailsReadModel>>, IRequireAuthorization
{
    public async Task<Result<GetFileDetailsReadModel>> HandleAsync(
        GetFileDetailsQuery query,
        CancellationToken cancellationToken)
    {
        var file = await filesReadRepository.GetDetailsByIdAsync(query.Id, cancellationToken);

        if (file is null || !fileAccessPolicy.CanRead(new FilesFilter(Type: file.Type, UserId: file.UserId)))
        {
            return Result.Failure<GetFileDetailsReadModel>(Error.NotFound("File was not found."));
        }

        var actions = fileManagerActions.ForFile(
            type: file.Type,
            userId: file.UserId,
            status: file.Status,
            contentType: file.ContentType,
            size: file.Size,
            versionId: file.VersionId);

        return Result.Success(new GetFileDetailsReadModel(file, actions));
    }
}
