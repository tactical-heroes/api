using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Constants;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Models;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreateContentUploadUrl;

public sealed class CreateFileContentUploadUrlHandler(
    IFilesRepository filesRepository,
    IFileStorage fileStorage,
    FileAccessPolicy fileAccessPolicy)
    : ICommandHandler<CreateFileContentUploadUrlCommand, Result<FileUploadUrl>>, IRequireAuthorization
{
    public async Task<Result<FileUploadUrl>> HandleAsync(
        CreateFileContentUploadUrlCommand command,
        CancellationToken cancellationToken)
    {
        var id = FileId.Create(command.Id);
        var contentType = FileContentType.Create(command.ContentType);
        var size = FileSize.Create(command.Size);
        var validation = Result.Combine(id, contentType, size);
        if (validation.IsFailure)
        {
            return Result.Failure<FileUploadUrl>(validation.Errors);
        }

        var file = await filesRepository.GetByIdAsync(id.Value, cancellationToken);
        if (file is null || !fileAccessPolicy.CanUpdate(file))
        {
            return Result.Failure<FileUploadUrl>(Error.NotFound("File was not found."));
        }

        var started = file.BeginContentUpdate();
        if (started.IsFailure)
        {
            return Result.Failure<FileUploadUrl>(started.Errors);
        }

        var upload = await fileStorage.GetPresignedUploadUrlAsync(
            key: file.StorageKey.Value,
            contentType: contentType.Value.Value,
            size: size.Value.Value,
            metadata: new Dictionary<string, string>
            {
                [FileMetadataNames.OperationAttemptId] = started.Value.Value.ToString()
            },
            cancellationToken: cancellationToken);
        filesRepository.Update(file);

        return Result.Success(new FileUploadUrl(file.Id.Value, upload));
    }
}
