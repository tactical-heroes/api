using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Storage;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CompleteUpload;

public sealed class CompleteFileUploadHandler(
    IFilesRepository filesRepository,
    IFileStorage fileStorage,
    FileAccessPolicy fileAccessPolicy,
    FileStorageVersionService fileStorageVersionService)
    : ICommandHandler<CompleteFileUploadCommand, Result>, IRequireAuthorization
{
    public async Task<Result> HandleAsync(CompleteFileUploadCommand command, CancellationToken cancellationToken)
    {
        var id = FileId.Create(command.Id);
        if (id.IsFailure)
        {
            return Result.Failure(id.Errors);
        }

        var file = await filesRepository.GetByIdAsync(id.Value, cancellationToken);
        if (file is null)
        {
            return Result.Failure(Error.NotFound("File was not found."));
        }

        var canComplete = file.Status == FileStatus.Updating
            ? fileAccessPolicy.CanUpdate(file)
            : fileAccessPolicy.CanCreate(file)
                || (file.Status == FileStatus.Ready && fileAccessPolicy.CanUpdate(file));
        if (!canComplete)
        {
            return Result.Failure(Error.NotFound("File was not found."));
        }

        if (file.Status == FileStatus.Updating)
        {
            return await CompleteContentUpdateAsync(file, cancellationToken);
        }

        var metadata = file.VersionId is { } acceptedVersion
            ? await fileStorage.GetMetadataAsync(
                key: file.StorageKey.Value,
                versionId: acceptedVersion.Value,
                cancellationToken: cancellationToken)
            : await fileStorage.GetMetadataAsync(file.StorageKey.Value, cancellationToken);
        if (metadata is null)
        {
            return Result.Failure(Error.Conflict("File content has not been uploaded."));
        }

        var contentType = FileContentType.Create(metadata.ContentType);
        var size = FileSize.Create(metadata.Size);
        var versionId = FileVersionId.Create(metadata.VersionId);
        if (contentType.IsFailure || size.IsFailure || versionId.IsFailure)
        {
            return Result.Failure(Error.Conflict("Uploaded file metadata is invalid."));
        }

        var previousStatus = file.Status;
        var result = file.CompleteUpload(
            contentType: contentType.Value,
            size: size.Value,
            versionId: versionId.Value);
        if (result.IsSuccess && previousStatus != file.Status)
        {
            filesRepository.Update(file);
        }

        return result;
    }

    private async Task<Result> CompleteContentUpdateAsync(File file, CancellationToken cancellationToken)
    {
        if (file.OperationAttemptId is not { } attemptId)
        {
            return Result.Failure(Error.Conflict("File content upload is no longer available."));
        }

        var metadata = await fileStorageVersionService.FindAsync(
            key: file.StorageKey,
            canAccept: candidate => FileContentUpdatePolicy.CanAccept(
                metadata: candidate,
                activeVersion: file.VersionId,
                contentUpdateAttemptId: attemptId),
            excludedVersion: file.VersionId,
            cancellationToken: cancellationToken);
        if (metadata is null)
        {
            return Result.Failure(Error.Conflict("File content update has not been uploaded."));
        }

        var result = file.CompleteContentUpdate(
            contentUpdateAttemptId: attemptId,
            contentType: FileContentType.Create(metadata.ContentType).Value,
            size: FileSize.Create(metadata.Size).Value,
            versionId: FileVersionId.Create(metadata.VersionId).Value);
        if (result.IsSuccess)
        {
            filesRepository.Update(file);
        }

        return result;
    }
}
