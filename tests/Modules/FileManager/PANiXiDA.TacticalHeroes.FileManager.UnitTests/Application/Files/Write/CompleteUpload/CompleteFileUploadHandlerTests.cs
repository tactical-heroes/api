using System.Collections.ObjectModel;

using NSubstitute.ExceptionExtensions;

using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Constants;
using PANiXiDA.Core.Application.Storage.Models;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CompleteUpload;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Write.CompleteUpload;

public sealed class CompleteFileUploadHandlerTests
{
    private readonly IFilesRepository _files = Substitute.For<IFilesRepository>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
    private readonly Guid _userId = Guid.NewGuid();

    public CompleteFileUploadHandlerTests()
    {
        _user.IsAuthenticated.Returns(true);
        _user.UserId.Returns(_userId);
    }

    [Theory(DisplayName = "Complete upload handler should use storage metadata when creation scope is permitted")]
    [InlineData("Personal", false, "file-manager.personal-files.create.own")]
    [InlineData("Personal", true, "file-manager.personal-files.create.all")]
    [InlineData("Avatar", false, "file-manager.avatars.create")]
    public async Task HandleAsync_Should_UseStorageMetadata_When_CreationScopeIsPermitted(
        string type,
        bool foreignOwner,
        string permission)
    {
        var ct = TestContext.Current.CancellationToken;
        _user.HasPermission(permission).Returns(true);
        var file = CreateFile(type, foreignOwner ? Guid.NewGuid() : _userId);
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _storage.GetMetadataAsync(file.StorageKey.Value, ct)
            .Returns(new FileMetadata("TEXT/PLAIN", 7, ReadOnlyDictionary<string, string>.Empty, "initial-version"));

        var result = await CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct);

        result.IsSuccess.ShouldBeTrue();
        file.Status.ShouldBe(FileStatus.Ready);
        file.ContentType!.Value.ShouldBe("text/plain");
        file.Size!.Value.ShouldBe(7);
        _files.Received(1).Update(file);
        _files.DidNotReceiveWithAnyArgs().Delete(default!);
        await _storage.Received(1).GetMetadataAsync(file.StorageKey.Value, ct);
        await _storage.DidNotReceiveWithAnyArgs().DownloadAsync(default!, ct);
        await _storage.DidNotReceiveWithAnyArgs().UploadAsync(default!, default!, default!, ct);
    }

    [Theory(DisplayName = "Complete upload handler should avoid updating metadata when upload is already complete")]
    [InlineData("Personal", "file-manager.personal-files.create.own")]
    [InlineData("Avatar", "file-manager.avatars.create")]
    [InlineData("Personal", "file-manager.personal-files.update.own")]
    [InlineData("Avatar", "file-manager.avatars.update")]
    public async Task HandleAsync_Should_AvoidUpdatingMetadata_When_UploadIsAlreadyComplete(
        string type,
        string permission)
    {
        var ct = TestContext.Current.CancellationToken;
        _user.HasPermission(permission).Returns(true);
        var file = CreateFile(type, _userId);
        file.CompleteUpload(
            FileContentType.Create("text/plain").Value,
            FileSize.Create(4).Value,
            FileVersionId.Create("initial-version").Value);
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _storage.GetMetadataAsync(file.StorageKey.Value, file.VersionId!.Value, ct)
            .Returns(new FileMetadata("text/plain", 4, ReadOnlyDictionary<string, string>.Empty, "initial-version"));

        var result = await CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct);

        result.IsSuccess.ShouldBeTrue();
        file.Status.ShouldBe(FileStatus.Ready);
        _files.DidNotReceiveWithAnyArgs().Update(default!);
        await _storage.Received(1).GetMetadataAsync(file.StorageKey.Value, file.VersionId!.Value, ct);
        await _storage.DidNotReceive().GetMetadataAsync(file.StorageKey.Value, ct);
    }

    [Theory(DisplayName = "Complete upload handler should hide the file when creation permission does not cover it")]
    [InlineData("Personal", false, "")]
    [InlineData("Personal", true, "file-manager.personal-files.create.own")]
    [InlineData("Personal", false, "file-manager.personal-files.read.all")]
    [InlineData("Personal", false, "file-manager.personal-files.update.own")]
    [InlineData("Avatar", false, "file-manager.personal-files.create.all")]
    [InlineData("Avatar", false, "file-manager.avatars.read")]
    public async Task HandleAsync_Should_HideFile_When_CreationPermissionDoesNotCoverIt(
        string type,
        bool foreignOwner,
        string permission)
    {
        _user.HasPermission(permission).Returns(true);
        var file = CreateFile(type, foreignOwner ? Guid.NewGuid() : _userId);
        _files.GetByIdAsync(file.Id, Arg.Any<CancellationToken>()).Returns(file);

        var result = await CreateHandler().HandleAsync(
            new CompleteFileUploadCommand(file.Id.Value),
            TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.NotFound, "File was not found.");
        file.Status.ShouldBe(FileStatus.PendingUpload);
        _files.DidNotReceiveWithAnyArgs().Update(default!);
        _storage.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory(DisplayName = "Complete upload handler should reject lookup when identifier is invalid or missing")]
    [InlineData(false, ErrorType.NotFound)]
    [InlineData(true, ErrorType.Validation)]
    public async Task HandleAsync_Should_RejectLookup_When_IdentifierIsInvalidOrMissing(
        bool emptyId,
        ErrorType errorType)
    {
        var command = new CompleteFileUploadCommand(emptyId ? Guid.Empty : Guid.NewGuid());

        var result = await CreateHandler().HandleAsync(command, TestContext.Current.CancellationToken);

        result.Errors.ShouldContain(error => error.Type == errorType);
        _files.DidNotReceiveWithAnyArgs().Update(default!);
        _storage.ReceivedCalls().ShouldBeEmpty();
        if (emptyId)
        {
            _files.ReceivedCalls().ShouldBeEmpty();
        }
    }

    [Theory(DisplayName = "Complete upload handler should preserve pending metadata when stored content is unusable")]
    [InlineData(null, 0)]
    [InlineData("text/*", 4)]
    [InlineData("text/plain", 0)]
    public async Task HandleAsync_Should_PreservePendingMetadata_When_StoredContentIsUnusable(
        string? contentType,
        long size)
    {
        var ct = TestContext.Current.CancellationToken;
        _user.HasPermission("file-manager.personal-files.create.own").Returns(true);
        var file = CreateFile("Personal", _userId);
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        FileMetadata? metadata = contentType is null ? null : new FileMetadata(
            contentType,
            size,
            ReadOnlyDictionary<string, string>.Empty,
            "initial-version");
        _storage.GetMetadataAsync(file.StorageKey.Value, ct).Returns(metadata);

        var result = await CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct);

        result.ShouldHaveSingleError(
            ErrorType.Conflict,
            contentType is null ? "File content has not been uploaded." : "Uploaded file metadata is invalid.");
        file.Status.ShouldBe(FileStatus.PendingUpload);
        file.ContentType.ShouldBeNull();
        file.Size.ShouldBeNull();
        _files.DidNotReceiveWithAnyArgs().Update(default!);
        _files.DidNotReceiveWithAnyArgs().Delete(default!);
        await _storage.DidNotReceiveWithAnyArgs().DeleteAsync(default!, ct);
    }

    [Fact(DisplayName = "Complete upload handler should preserve deletion intent when file is being deleted")]
    public async Task HandleAsync_Should_PreserveDeletionIntent_When_FileIsBeingDeleted()
    {
        var ct = TestContext.Current.CancellationToken;
        _user.HasPermission("file-manager.personal-files.create.own").Returns(true);
        var file = CreateFile("Personal", _userId);
        file.BeginDeletion();
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _storage.GetMetadataAsync(file.StorageKey.Value, ct)
            .Returns(new FileMetadata("text/plain", 4, ReadOnlyDictionary<string, string>.Empty, "initial-version"));

        var result = await CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct);

        result.ShouldHaveSingleError(ErrorType.Conflict, "Only pending uploads can be completed.");
        file.Status.ShouldBe(FileStatus.Deleting);
        _files.DidNotReceiveWithAnyArgs().Update(default!);
    }

    [Theory(DisplayName = "Complete upload handler should preserve confirmed metadata when storage metadata differs")]
    [InlineData("text/plain", 5)]
    [InlineData("application/octet-stream", 4)]
    public async Task HandleAsync_Should_PreserveConfirmedMetadata_When_StorageMetadataDiffers(
        string contentType,
        long size)
    {
        var ct = TestContext.Current.CancellationToken;
        _user.HasPermission("file-manager.personal-files.create.own").Returns(true);
        var file = CreateFile("Personal", _userId);
        file.CompleteUpload(
            FileContentType.Create("text/plain").Value,
            FileSize.Create(4).Value,
            FileVersionId.Create("initial").Value);
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _storage.GetMetadataAsync(file.StorageKey.Value, file.VersionId!.Value, ct)
            .Returns(new FileMetadata(contentType, size, ReadOnlyDictionary<string, string>.Empty, "initial-version"));

        var result = await CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct);

        result.ShouldHaveSingleError(ErrorType.Conflict, "File content cannot be replaced after upload.");
        file.Status.ShouldBe(FileStatus.Ready);
        file.ContentType!.Value.ShouldBe("text/plain");
        file.Size!.Value.ShouldBe(4);
        _files.DidNotReceiveWithAnyArgs().Update(default!);
    }

    [Theory(DisplayName = "Complete upload handler should propagate storage failures when metadata lookup fails")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_PropagateStorageFailures_When_MetadataLookupFails(bool cancelled)
    {
        var ct = TestContext.Current.CancellationToken;
        _user.HasPermission("file-manager.personal-files.create.own").Returns(true);
        var file = CreateFile("Personal", _userId);
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        Exception failure = cancelled ? new OperationCanceledException(ct) : new IOException("Storage unavailable");
        _storage.GetMetadataAsync(file.StorageKey.Value, ct).ThrowsAsync(failure);

        var thrown = await Record.ExceptionAsync(() =>
            CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct));

        thrown.ShouldBeSameAs(failure);
        file.Status.ShouldBe(FileStatus.PendingUpload);
        _files.DidNotReceiveWithAnyArgs().Update(default!);
        _files.DidNotReceiveWithAnyArgs().Delete(default!);
    }

    [Fact(DisplayName = "Upload completion should reject storage without a version when content is present")]
    public async Task HandleAsync_Should_RejectUnversionedContent_When_ContentIsPresent()
    {
        var ct = TestContext.Current.CancellationToken;
        _user.HasPermission("file-manager.avatars.create").Returns(true);
        var file = CreateFile("Avatar", _userId);
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _storage.GetMetadataAsync(file.StorageKey.Value, ct)
            .Returns(new FileMetadata("text/plain", 4, ReadOnlyDictionary<string, string>.Empty));

        var result = await CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct);

        result.IsFailure.ShouldBeTrue();
        file.Status.ShouldBe(FileStatus.PendingUpload);
        _files.DidNotReceive().Update(file);
    }

    [Theory(DisplayName = "Complete upload should accept replacement metadata when update scope is permitted")]
    [InlineData("Personal", false, "file-manager.personal-files.update.own")]
    [InlineData("Personal", true, "file-manager.personal-files.update.all")]
    [InlineData("Avatar", false, "file-manager.avatars.update")]
    public async Task HandleAsync_Should_AcceptReplacementMetadata_When_UpdateScopeIsPermitted(
        string type, bool foreignOwner, string permission)
    {
        var ct = TestContext.Current.CancellationToken;
        var file = CreateUpdatingFile(type, foreignOwner ? Guid.NewGuid() : _userId);
        var attemptId = file.OperationAttemptId;
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _user.HasPermission(permission).Returns(true);
        _storage.GetMetadataAsync(file.StorageKey.Value, ct).Returns(ReplacementMetadata(file));

        var result = await CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct);

        result.IsSuccess.ShouldBeTrue();
        file.Status.ShouldBe(FileStatus.Ready);
        file.OperationAttemptId.ShouldBeNull();
        file.VersionId!.Value.ShouldBe("replacement");
        file.ContentType!.Value.ShouldBe("application/octet-stream");
        file.Size!.Value.ShouldBe(7);
        attemptId.ShouldNotBeNull();
        _files.Received(1).Update(file);
    }

    [Theory(DisplayName = "Complete upload should retain active content when the replacement is unusable")]
    [InlineData("missing")]
    [InlineData("operation")]
    [InlineData("version")]
    [InlineData("versionless")]
    [InlineData("content-type")]
    [InlineData("size")]
    public async Task HandleAsync_Should_RetainActiveContent_When_TheReplacementIsUnusable(string condition)
    {
        var ct = TestContext.Current.CancellationToken;
        var file = CreateUpdatingFile("Avatar", _userId);
        var attemptId = file.OperationAttemptId;
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _user.HasPermission("file-manager.avatars.update").Returns(true);
        FileMetadata? metadata = condition == "missing" ? null : ReplacementMetadata(file) with
        {
            VersionId = condition == "version" ? "initial" : condition == "versionless" ? null : "replacement",
            ContentType = condition == "content-type" ? "text/*" : "application/octet-stream",
            Size = condition == "size" ? 0 : 7,
            Metadata = new Dictionary<string, string>
            {
                [FileMetadataNames.OperationAttemptId] = condition == "operation"
                    ? Guid.NewGuid().ToString() : attemptId!.Value.ToString()
            }
        };
        _storage.GetMetadataAsync(file.StorageKey.Value, ct).Returns(metadata);
        _storage.GetVersionsAsync(file.StorageKey.Value, ct).Returns(VersionsAsync());

        var result = await CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct);

        result.ShouldHaveSingleError(ErrorType.Conflict, "File content update has not been uploaded.");
        file.Status.ShouldBe(FileStatus.Updating);
        file.OperationAttemptId.ShouldBe(attemptId);
        file.VersionId!.Value.ShouldBe("initial");
        file.ContentType!.Value.ShouldBe("text/plain");
        file.Size!.Value.ShouldBe(4);
        _files.DidNotReceive().Update(file);
    }

    [Fact(DisplayName = "Complete upload should find the matching version when another attempt is current in storage")]
    public async Task HandleAsync_Should_FindMatchingVersion_When_AnotherAttemptIsCurrentInStorage()
    {
        var ct = TestContext.Current.CancellationToken;
        var file = CreateUpdatingFile("Avatar", _userId);
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _user.HasPermission("file-manager.avatars.update").Returns(true);
        var current = ReplacementMetadata(file) with
        {
            VersionId = "unrelated",
            Metadata = new Dictionary<string, string>
            {
                [FileMetadataNames.OperationAttemptId] = Guid.NewGuid().ToString()
            }
        };
        _storage.GetMetadataAsync(file.StorageKey.Value, ct).Returns(current);
        _storage.GetVersionsAsync(file.StorageKey.Value, ct)
            .Returns(VersionsAsync("initial", "unrelated", "replacement"));
        _storage.GetMetadataAsync(file.StorageKey.Value, "replacement", ct).Returns(ReplacementMetadata(file));

        var result = await CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct);

        result.IsSuccess.ShouldBeTrue();
        file.VersionId!.Value.ShouldBe("replacement");
        file.Status.ShouldBe(FileStatus.Ready);
        await _storage.DidNotReceive().GetMetadataAsync(file.StorageKey.Value, "initial", ct);
        _files.Received(1).Update(file);
    }

    [Theory(DisplayName = "Complete upload should conceal an updating file when update permission does not cover it")]
    [InlineData(false, "file-manager.personal-files.create.own")]
    [InlineData(false, "file-manager.personal-files.read.all")]
    [InlineData(true, "file-manager.personal-files.update.own")]
    public async Task HandleAsync_Should_ConcealUpdatingFile_When_UpdatePermissionDoesNotCoverIt(
        bool foreignOwner, string permission)
    {
        var file = CreateUpdatingFile("Personal", foreignOwner ? Guid.NewGuid() : _userId);
        _files.GetByIdAsync(file.Id, Arg.Any<CancellationToken>()).Returns(file);
        _user.HasPermission(permission).Returns(true);

        var result = await CreateHandler().HandleAsync(
            new CompleteFileUploadCommand(file.Id.Value), TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.NotFound, "File was not found.");
        file.Status.ShouldBe(FileStatus.Updating);
        _storage.ReceivedCalls().ShouldBeEmpty();
        _files.DidNotReceive().Update(file);
    }

    [Theory(DisplayName = "Complete upload should propagate storage failures when replacement lookup fails")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_PropagateStorageFailures_When_ReplacementLookupFails(bool cancelled)
    {
        var ct = TestContext.Current.CancellationToken;
        var file = CreateUpdatingFile("Avatar", _userId);
        var attemptId = file.OperationAttemptId;
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _user.HasPermission("file-manager.avatars.update").Returns(true);
        Exception failure = cancelled ? new OperationCanceledException(ct) : new IOException("Storage failed.");
        _storage.GetMetadataAsync(file.StorageKey.Value, ct).ThrowsAsync(failure);

        var thrown = await Record.ExceptionAsync(() =>
            CreateHandler().HandleAsync(new CompleteFileUploadCommand(file.Id.Value), ct));

        thrown.ShouldBeSameAs(failure);
        file.VersionId!.Value.ShouldBe("initial");
        file.Status.ShouldBe(FileStatus.Updating);
        file.OperationAttemptId.ShouldBe(attemptId);
        _files.DidNotReceive().Update(file);
    }

    private static File CreateUpdatingFile(string type, Guid ownerId)
    {
        var file = CreateFile(type, ownerId);
        file.CompleteUpload(
            contentType: FileContentType.Create("text/plain").Value,
            size: FileSize.Create(4).Value,
            versionId: FileVersionId.Create("initial").Value);
        file.BeginContentUpdate();
        return file;
    }

    private static FileMetadata ReplacementMetadata(File file)
    {
        return new FileMetadata(
            ContentType: "application/octet-stream",
            Size: 7,
            Metadata: new Dictionary<string, string>
            {
                [FileMetadataNames.OperationAttemptId] = file.OperationAttemptId!.Value.ToString()
            },
            VersionId: "replacement");
    }

    private static async IAsyncEnumerable<FileVersion> VersionsAsync(params string[] versionIds)
    {
        await Task.CompletedTask;
        foreach (var id in versionIds)
        {
            yield return new FileVersion(id, DateTimeOffset.UtcNow);
        }
    }

    private static File CreateFile(string type, Guid ownerId)
    {
        var fileType = FileType.FromName(type);
        return File.Create(
            name: FileName.Create("file.txt").Value,
            type: fileType,
            userId: fileType == FileType.Personal ? UserId.Create(ownerId).Value : null)
            .Value;
    }

    private CompleteFileUploadHandler CreateHandler()
    {
        return new CompleteFileUploadHandler(
            filesRepository: _files,
            fileAccessPolicy: new FileAccessPolicy(_user),
            fileUploadCompletionService: new FileUploadCompletionService(
                filesRepository: _files,
                fileStorage: _storage,
                fileStorageVersionService: new FileStorageVersionService(_storage)));
    }
}
