using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;

namespace PANiXiDA.TacticalHeroes.FileManager.Domain.Files;

public sealed class File : AggregateRoot<FileId>
{
    private File(
        FileId id,
        FileName name,
        FileType type,
        UserId? userId,
        FileStorageKey storageKey)
        : base(id)
    {
        Name = name;
        Type = type;
        UserId = userId;
        StorageKey = storageKey;
        Status = FileStatus.PendingUpload;
    }

    public FileName Name { get; private set; }
    public FileStorageKey StorageKey { get; private set; }
    public FileType Type { get; private set; }
    public UserId? UserId { get; private set; }
    public FolderId? FolderId { get; private set; }
    public FileStatus Status { get; private set; }
    public FileContentType? ContentType { get; private set; }
    public FileSize? Size { get; private set; }
    public FileVersionId? VersionId { get; private set; }
    public FileOperationAttemptId? OperationAttemptId { get; private set; }

    public static Result<File> Create(
        FileName name,
        FileType type,
        UserId? userId)
    {
        var validation = ValidateOwnership(type, userId);
        if (validation.IsFailure)
        {
            return Result.Failure<File>(validation.Errors);
        }

        var id = FileId.New();
        var storageKey = FileStorageKey.Create(id: id, type: type, userId: userId).Value;

        return Result.Success(new File(
            id: id,
            name: name,
            type: type,
            userId: userId,
            storageKey: storageKey));
    }

    public static bool CanEditMetadata(FileStatus status)
    {
        return CanBeginDeletion(status) && status != FileStatus.Deleting;
    }

    public static bool CanBeginDeletion(FileStatus status)
    {
        return status != FileStatus.Relocating && status != FileStatus.Updating;
    }

    public static bool CanReplaceContent(FileStatus status)
    {
        return status == FileStatus.Ready;
    }

    public static bool HasDownloadableStatus(FileStatus status)
    {
        return status == FileStatus.Ready || status == FileStatus.Updating || status == FileStatus.Relocating;
    }

    public Result Update(FileName name, FileType type, UserId? userId, Folder? folder)
    {
        var conflict = GetMetadataChangeConflict(
            operation: "updated",
            updatingConflict: "File metadata cannot be changed while content is being updated.");
        if (conflict is not null)
        {
            return Result.Failure(conflict);
        }

        var validation = Result.Combine(
            ValidateOwnership(type, userId),
            ValidateFolder(folder: folder, type: type, userId: userId));
        if (validation.IsFailure)
        {
            return validation;
        }

        if (Type != type || UserId != userId)
        {
            if (!CanReplaceContent(Status) || VersionId is null || ContentType is null || Size is null)
            {
                return Result.Failure(Error.Conflict("Only ready files can change type or owner."));
            }

            OperationAttemptId = FileOperationAttemptId.New();
            Status = FileStatus.Relocating;
        }

        Name = name;
        Type = type;
        UserId = userId;
        FolderId = folder?.Id;

        return Result.Success();
    }

    public Result CompleteRelocation(FileOperationAttemptId attemptId, FileVersionId versionId)
    {
        if (Status != FileStatus.Relocating || OperationAttemptId != attemptId)
        {
            return Result.Failure(Error.Conflict("File relocation is no longer available."));
        }

        StorageKey = FileStorageKey.Create(id: Id, type: Type, userId: UserId).Value;
        VersionId = versionId;
        OperationAttemptId = null;
        Status = FileStatus.Ready;

        return Result.Success();
    }

    public Result<FileContentType> GetDownloadContentType()
    {
        if (!HasDownloadableStatus(Status)
            || ContentType is not { } contentType)
        {
            return Result.Failure<FileContentType>(Error.Conflict("File is not ready for download."));
        }

        return Result.Success(contentType);
    }

    public Result Rename(FileName name)
    {
        if (GetMetadataChangeConflict("renamed") is { } conflict)
        {
            return Result.Failure(conflict);
        }

        Name = name;

        return Result.Success();
    }

    public Result MoveTo(Folder? folder)
    {
        if (GetMetadataChangeConflict("moved") is { } conflict)
        {
            return Result.Failure(conflict);
        }

        var validation = ValidateFolder(folder: folder, type: Type, userId: UserId);
        if (validation.IsFailure)
        {
            return validation;
        }

        FolderId = folder?.Id;

        return Result.Success();
    }

    public Result CompleteUpload(
        FileContentType contentType,
        FileSize size,
        FileVersionId versionId)
    {
        if (Status == FileStatus.Ready)
        {
            if (ContentType != contentType
                || Size != size
                || VersionId != versionId)
            {
                return Result.Failure(Error.Conflict("File content cannot be replaced after upload."));
            }

            return Result.Success();
        }

        if (Status != FileStatus.PendingUpload)
        {
            return Result.Failure(
                Error.Conflict("Only pending uploads can be completed."));
        }

        ContentType = contentType;
        Size = size;
        VersionId = versionId;
        Status = FileStatus.Ready;

        return Result.Success();
    }

    public Result<FileOperationAttemptId> BeginContentUpdate()
    {
        if (!CanReplaceContent(Status))
        {
            return Result.Failure<FileOperationAttemptId>(
                Error.Conflict("Only ready file content can be replaced."));
        }

        OperationAttemptId = FileOperationAttemptId.New();
        Status = FileStatus.Updating;

        return Result.Success(OperationAttemptId);
    }

    public Result CompleteContentUpdate(
        FileOperationAttemptId contentUpdateAttemptId,
        FileContentType contentType,
        FileSize size,
        FileVersionId versionId)
    {
        if (Status != FileStatus.Updating || OperationAttemptId != contentUpdateAttemptId || VersionId == versionId)
        {
            return Result.Failure(Error.Conflict("File content upload is no longer available."));
        }

        ContentType = contentType;
        Size = size;
        VersionId = versionId;
        OperationAttemptId = null;
        Status = FileStatus.Ready;

        return Result.Success();
    }

    public Result CancelContentUpdate(FileOperationAttemptId contentUpdateAttemptId)
    {
        if (Status != FileStatus.Updating || OperationAttemptId != contentUpdateAttemptId)
        {
            return Result.Failure(Error.Conflict("File content upload is no longer available."));
        }

        OperationAttemptId = null;
        Status = FileStatus.Ready;

        return Result.Success();
    }

    public Result BeginDeletion()
    {
        if (!CanBeginDeletion(Status))
        {
            var operation = Status == FileStatus.Relocating ? "relocated" : "updated";
            return Result.Failure(Error.Conflict($"A file being {operation} cannot be deleted."));
        }

        if (Status == FileStatus.Deleting)
        {
            return Result.Success();
        }

        Status = FileStatus.Deleting;

        return Result.Success();
    }

    private static Result ValidateOwnership(FileType type, UserId? userId)
    {
        if (type == FileType.Personal && userId is null)
        {
            return Result.Failure(
                Error.Validation("Personal files require a user id.")
                    .WithField(nameof(UserId)));
        }

        if (type != FileType.Personal && userId is not null)
        {
            return Result.Failure(
                Error.Validation("Only personal files can have a user id.")
                    .WithField(nameof(UserId)));
        }

        return Result.Success();
    }

    private static Result ValidateFolder(Folder? folder, FileType type, UserId? userId)
    {
        if (folder is not null)
        {
            if (type != folder.AllowedFileType)
            {
                return Result.Failure(
                    Error.Validation("File type must match the folder's allowed file type.")
                        .WithField(nameof(FolderId)));
            }

            if (userId != folder.UserId)
            {
                return Result.Failure(
                    Error.Validation("File and folder user ids must match.")
                        .WithField(nameof(FolderId)));
            }
        }

        return Result.Success();
    }

    private Error? GetMetadataChangeConflict(string operation, string? updatingConflict = null)
    {
        if (CanEditMetadata(Status))
        {
            return null;
        }

        if (Status == FileStatus.Updating && updatingConflict is not null)
        {
            return Error.Conflict(updatingConflict);
        }

        var state = Status == FileStatus.Relocating ? "relocated"
            : Status == FileStatus.Updating ? "updated"
            : "deleted";

        return Error.Conflict($"A file being {state} cannot be {operation}.");
    }
}
