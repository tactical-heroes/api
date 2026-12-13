using Microsoft.Extensions.Logging;

using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Constants;
using PANiXiDA.Core.Application.Storage.Models;

using PANiXiDA.TacticalHeroes.FileManager.Domain.Files;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Deferred.ReconcileVersions;

public sealed class ReconcileFileVersionsHandler(
    IFilesRepository filesRepository,
    IFileStorage fileStorage,
    ILogger<ReconcileFileVersionsHandler> logger)
    : ICommandHandler<ReconcileFileVersionsCommand, Result>
{
    public async Task<Result> HandleAsync(ReconcileFileVersionsCommand command, CancellationToken cancellationToken)
    {
        var id = FileId.Create(command.FileId);
        var key = FileStorageKey.Create(command.StorageKey);
        var attempt = FileOperationAttemptId.Create(command.OperationAttemptId);
        var validation = Result.Combine(id, key, attempt);
        if (validation.IsFailure)
        {
            return Result.Failure(validation.Errors);
        }

        var file = await filesRepository.GetReadySnapshotAsync(
            id: id.Value,
            storageKey: key.Value,
            cancellationToken: cancellationToken);
        if (file?.VersionId is not { } active)
        {
            return Result.Success();
        }

        // Only peel off current versions signed for this URL. Version IDs have no ordering.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var current = await fileStorage.GetMetadataAsync(command.StorageKey, cancellationToken);
        while (current?.VersionId is { } versionId
            && versionId != active.Value
            && IsFromAttempt(current, attempt.Value)
            && seen.Add(versionId))
        {
            var confirmed = await fileStorage.GetMetadataAsync(
                key: command.StorageKey,
                versionId: active.Value,
                cancellationToken: cancellationToken);
            if (confirmed?.VersionId != active.Value)
            {
                logger.LogWarning("Active storage version is missing for file {FileId}", command.FileId);
                break;
            }

            var latest = await filesRepository.GetReadySnapshotAsync(
                id: id.Value,
                storageKey: key.Value,
                cancellationToken: cancellationToken);
            if (latest?.VersionId != active)
            {
                break;
            }

            await fileStorage.DeleteAsync(
                key: command.StorageKey,
                versionId: versionId,
                cancellationToken: cancellationToken);
            current = await fileStorage.GetMetadataAsync(command.StorageKey, cancellationToken);
        }

        return Result.Success();
    }

    private static bool IsFromAttempt(FileMetadata metadata, FileOperationAttemptId attempt)
    {
        return FileVersionId.Create(metadata.VersionId).IsSuccess
            && metadata.Metadata.TryGetValue(FileMetadataNames.OperationAttemptId, out var value)
            && Guid.TryParse(value, out var storedId)
            && storedId == attempt.Value;
    }
}
