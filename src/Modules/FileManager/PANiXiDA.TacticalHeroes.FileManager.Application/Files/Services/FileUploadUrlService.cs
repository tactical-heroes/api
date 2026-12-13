using PANiXiDA.Core.Application.Messaging.Scheduling;
using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Constants;
using PANiXiDA.Core.Application.Storage.Models;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Options.FileVersionReconciliation;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Deferred.ReconcileVersions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;

public sealed class FileUploadUrlService(
    IFileStorage fileStorage,
    IScheduler scheduler,
    FileVersionReconciliationOptions options)
{
    private const int CheckCount = 3;

    public async Task<PresignedUploadUrl> CreateAsync(
        File file,
        FileContentType contentType,
        FileSize size,
        FileOperationAttemptId attemptId,
        CancellationToken cancellationToken)
    {
        var upload = await fileStorage.GetPresignedUploadUrlAsync(
            key: file.StorageKey.Value,
            contentType: contentType.Value,
            size: size.Value,
            metadata: new Dictionary<string, string>
            {
                [FileMetadataNames.OperationAttemptId] = attemptId.Value.ToString()
            },
            cancellationToken: cancellationToken);

        var command = new ReconcileFileVersionsCommand(
            FileId: file.Id.Value,
            StorageKey: file.StorageKey.Value,
            OperationAttemptId: attemptId.Value);
        var deliverAt = upload.ExpiresAt.Add(options.InitialDelay);
        // A PUT started before expiry can finish after the first check.
        for (var check = 0; check < CheckCount; check++)
        {
            await scheduler.ScheduleAtAsync(
                command: command,
                deliverAt: deliverAt,
                cancellationToken: cancellationToken);
            deliverAt = deliverAt.Add(options.RecheckInterval);
        }

        return upload;
    }
}
