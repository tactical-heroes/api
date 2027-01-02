using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Storage;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.Download;

public sealed class DownloadFileHandler(
    IFilesRepository filesRepository,
    IFileStorage fileStorage,
    ICurrentUser currentUser,
    FileAccessPolicy fileAccessPolicy)
    : IQueryHandler<DownloadFileQuery, Result<FileDownloadReadModel>>, IRequireAuthorization
{
    public async Task<Result<FileDownloadReadModel>> HandleAsync(
        DownloadFileQuery query,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<FileDownloadReadModel>(
                Error.Unauthorized("A user account is required."));
        }

        var fileId = FileId.Create(query.Id);
        if (fileId.IsFailure)
        {
            return Result.Failure<FileDownloadReadModel>(fileId.Errors);
        }

        var file = await filesRepository.GetByIdAsync(id: fileId.Value, cancellationToken: cancellationToken);
        if (file is null || !fileAccessPolicy.CanRead(file))
        {
            return Result.Failure<FileDownloadReadModel>(Error.NotFound("File was not found."));
        }

        var contentType = file.GetDownloadContentType();
        if (contentType.IsFailure)
        {
            return Result.Failure<FileDownloadReadModel>(contentType.Errors);
        }

        if (file.VersionId is not { } versionId)
        {
            return Result.Failure<FileDownloadReadModel>(
                Error.Conflict("File content has no active storage version."));
        }

        Stream content;
        try
        {
            content = await fileStorage.DownloadAsync(
                key: file.StorageKey.Value,
                versionId: versionId.Value,
                cancellationToken: cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return Result.Failure<FileDownloadReadModel>(Error.NotFound("File content was not found."));
        }

        return Result.Success(new FileDownloadReadModel(
            Content: content,
            FileName: file.Name.Value,
            ContentType: contentType.Value.Value));
    }
}
