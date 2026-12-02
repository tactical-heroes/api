using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Models;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.Download;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;

public sealed class FileDownloadService(
    IFilesRepository filesRepository,
    IFileStorage fileStorage,
    ICurrentUser currentUser,
    FileAccessPolicy fileAccessPolicy)
{
    public async Task<Result<PresignedDownloadUrl>> GetUrlAsync(Guid id, CancellationToken cancellationToken)
    {
        var source = await GetSourceAsync(id, cancellationToken);
        if (source.IsFailure)
        {
            return Result.Failure<PresignedDownloadUrl>(source.Errors);
        }

        var download = await fileStorage.GetPresignedDownloadUrlAsync(
            key: source.Value.Key,
            versionId: source.Value.VersionId,
            fileName: source.Value.FileName,
            contentType: source.Value.ContentType,
            cancellationToken: cancellationToken);

        return Result.Success(download);
    }

    public async Task<Result<FileDownloadReadModel>> DownloadAsync(Guid id, CancellationToken cancellationToken)
    {
        var source = await GetSourceAsync(id, cancellationToken);
        if (source.IsFailure)
        {
            return Result.Failure<FileDownloadReadModel>(source.Errors);
        }

        var file = source.Value;
        Stream content;
        try
        {
            content = await fileStorage.DownloadAsync(
                key: file.Key,
                versionId: file.VersionId,
                cancellationToken: cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return Result.Failure<FileDownloadReadModel>(Error.NotFound("File content was not found."));
        }

        return Result.Success(new FileDownloadReadModel(
            Content: content,
            FileName: file.FileName,
            ContentType: file.ContentType));
    }

    private async Task<Result<DownloadSource>> GetSourceAsync(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<DownloadSource>(Error.Unauthorized("A user account is required."));
        }

        var fileId = FileId.Create(id);
        if (fileId.IsFailure)
        {
            return Result.Failure<DownloadSource>(fileId.Errors);
        }

        var file = await filesRepository.GetByIdAsync(id: fileId.Value, cancellationToken: cancellationToken);
        if (file is null || !fileAccessPolicy.CanRead(file))
        {
            return Result.Failure<DownloadSource>(Error.NotFound("File was not found."));
        }

        var contentType = file.GetDownloadContentType();
        if (contentType.IsFailure)
        {
            return Result.Failure<DownloadSource>(contentType.Errors);
        }

        if (file.VersionId is not { } versionId)
        {
            return Result.Failure<DownloadSource>(Error.Conflict("File content has no active storage version."));
        }

        return Result.Success(new DownloadSource(
            Key: file.StorageKey.Value,
            VersionId: versionId.Value,
            FileName: file.Name.Value,
            ContentType: contentType.Value.Value));
    }

    private sealed record DownloadSource(string Key, string VersionId, string FileName, string ContentType);
}
