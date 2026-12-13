using NSubstitute.ExceptionExtensions;

using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Messaging.Scheduling;
using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Constants;
using PANiXiDA.Core.Application.Storage.Models;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Options.FileVersionReconciliation;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Deferred.ReconcileVersions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreateContentUploadUrl;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Write.CreateContentUploadUrl;

public sealed class CreateFileContentUploadUrlHandlerTests
{
    private readonly IFilesRepository _files = Substitute.For<IFilesRepository>();
    private readonly IScheduler _scheduler = Substitute.For<IScheduler>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly ICurrentUser _user = Substitute.For<ICurrentUser>();
    private readonly Guid _userId = Guid.NewGuid();

    public CreateFileContentUploadUrlHandlerTests()
    {
        _user.IsAuthenticated.Returns(true);
        _user.UserId.Returns(_userId);
    }

    [Theory(DisplayName = "Content upload URL should reserve an operation when update scope is permitted")]
    [InlineData("Personal", true, "file-manager.personal-files.update.own")]
    [InlineData("Personal", false, "file-manager.personal-files.update.all")]
    [InlineData("Avatar", true, "file-manager.avatars.update")]
    public async Task HandleAsync_Should_ReserveOperation_When_UpdateScopeIsPermitted(
        string type, bool own, string permission)
    {
        var ct = TestContext.Current.CancellationToken;
        var file = CreateFile(type: type, ownerId: own ? _userId : Guid.NewGuid(), ready: true);
        _user.HasPermission(permission).Returns(true);
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        IReadOnlyDictionary<string, string>? signedMetadata = null;
        var upload = new PresignedUploadUrl(
            Url: "https://storage.example/key?signature=original",
            ExpiresAt: DateTimeOffset.UtcNow.AddMinutes(15),
            RequiredHeaders: new Dictionary<string, string> { ["Content-Type"] = "application/octet-stream" });
        _storage.GetPresignedUploadUrlAsync(
            file.StorageKey.Value,
            "application/octet-stream",
            7,
            Arg.Any<IReadOnlyDictionary<string, string>>(),
            ct)
            .Returns(call =>
            {
                file.Status.ShouldBe(FileStatus.Updating);
                signedMetadata = call.Arg<IReadOnlyDictionary<string, string>>();
                return upload;
            });

        var result = await CreateHandler().HandleAsync(
            new CreateFileContentUploadUrlCommand(file.Id.Value, "APPLICATION/OCTET-STREAM", 7), ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(file.Id.Value);
        result.Value.Upload.ShouldBeSameAs(upload);
        file.Status.ShouldBe(FileStatus.Updating);
        file.VersionId!.Value.ShouldBe("initial");
        file.ContentType!.Value.ShouldBe("text/plain");
        file.Size!.Value.ShouldBe(4);
        file.OperationAttemptId.ShouldNotBeNull();
        signedMetadata.ShouldNotBeNull();
        signedMetadata.ShouldHaveSingleItem().ShouldBe(new KeyValuePair<string, string>(
            FileMetadataNames.OperationAttemptId, file.OperationAttemptId.Value.ToString()));
        _scheduler.ReceivedCalls().ShouldHaveSingleItem();
        await _scheduler.Received(1).ScheduleAtAsync(
            new ReconcileFileVersionsCommand(file.Id.Value, file.StorageKey.Value, file.OperationAttemptId.Value),
            upload.ExpiresAt.AddMinutes(15),
            ct);
        _files.Received(1).Update(file);
        _files.DidNotReceiveWithAnyArgs().Add(default!);
        _files.DidNotReceiveWithAnyArgs().Delete(default!);
    }

    [Theory(DisplayName = "Content upload URL should hide the file when update access is unavailable")]
    [InlineData("Personal", true, "file-manager.personal-files.create.own", true)]
    [InlineData("Personal", false, "file-manager.personal-files.update.own", true)]
    [InlineData("Avatar", true, "file-manager.avatars.create", true)]
    [InlineData("Avatar", true, "file-manager.personal-files.update.all", true)]
    [InlineData("Avatar", true, "file-manager.avatars.update", false)]
    public async Task HandleAsync_Should_HideFile_When_UpdateAccessIsUnavailable(
        string type, bool own, string permission, bool authenticated)
    {
        var file = CreateFile(type: type, ownerId: own ? _userId : Guid.NewGuid(), ready: true);
        _files.GetByIdAsync(file.Id, Arg.Any<CancellationToken>()).Returns(file);
        _user.HasPermission(permission).Returns(true);
        _user.IsAuthenticated.Returns(authenticated);

        var result = await CreateHandler().HandleAsync(
            new CreateFileContentUploadUrlCommand(file.Id.Value, "text/plain", 7),
            TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.NotFound, "File was not found.");
        file.Status.ShouldBe(FileStatus.Ready);
        _storage.ReceivedCalls().ShouldBeEmpty();
        _files.DidNotReceive().Update(file);
    }

    [Theory(DisplayName = "Content upload URL should avoid signing when the file is not ready")]
    [InlineData("pending")]
    [InlineData("updating")]
    [InlineData("deleting")]
    [InlineData("relocating")]
    public async Task HandleAsync_Should_AvoidSigning_When_TheFileIsNotReady(string condition)
    {
        var file = CreateFile(type: "Avatar", ownerId: _userId, ready: condition != "pending");
        if (condition == "updating")
        {
            file.BeginContentUpdate();
        }
        if (condition == "deleting")
        {
            file.BeginDeletion();
        }
        if (condition == "relocating")
        {
            file.Update(
                name: file.Name, type: FileType.Personal, userId: UserId.Create(_userId).Value, folder: null);
        }
        var status = file.Status;
        var attemptId = file.OperationAttemptId;
        _files.GetByIdAsync(file.Id, Arg.Any<CancellationToken>()).Returns(file);
        _user.HasPermission(Arg.Any<string>()).Returns(true);

        var result = await CreateHandler().HandleAsync(
            new CreateFileContentUploadUrlCommand(file.Id.Value, "text/plain", 7),
            TestContext.Current.CancellationToken);

        result.Errors.ShouldContain(error => error.Type == ErrorType.Conflict);
        file.Status.ShouldBe(status);
        file.OperationAttemptId.ShouldBe(attemptId);
        _storage.ReceivedCalls().ShouldBeEmpty();
        _files.DidNotReceive().Update(file);
    }

    [Theory(DisplayName = "Content upload URL should reject the request when metadata or lookup is invalid")]
    [InlineData("id", ErrorType.Validation)]
    [InlineData("content-type", ErrorType.Validation)]
    [InlineData("size", ErrorType.Validation)]
    [InlineData("missing", ErrorType.NotFound)]
    public async Task HandleAsync_Should_RejectRequest_When_MetadataOrLookupIsInvalid(
        string condition, ErrorType expected)
    {
        var file = CreateFile(type: "Avatar", ownerId: _userId, ready: true);
        if (condition != "missing")
        {
            _files.GetByIdAsync(file.Id, Arg.Any<CancellationToken>()).Returns(file);
        }
        _user.HasPermission(Arg.Any<string>()).Returns(true);

        var result = await CreateHandler().HandleAsync(
            new CreateFileContentUploadUrlCommand(
                Id: condition == "id" ? Guid.Empty : file.Id.Value,
                ContentType: condition == "content-type" ? "text/*" : "text/plain",
                Size: condition == "size" ? 0 : 7),
            TestContext.Current.CancellationToken);

        result.Errors.ShouldContain(error => error.Type == expected);
        file.Status.ShouldBe(FileStatus.Ready);
        _storage.ReceivedCalls().ShouldBeEmpty();
        _files.DidNotReceive().Update(file);
    }

    [Theory(DisplayName = "Content upload URL should propagate the failure when signing cannot finish")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_PropagateFailure_When_SigningCannotFinish(bool cancelled)
    {
        var ct = TestContext.Current.CancellationToken;
        var file = CreateFile(type: "Avatar", ownerId: _userId, ready: true);
        _files.GetByIdAsync(file.Id, ct).Returns(file);
        _user.HasPermission("file-manager.avatars.update").Returns(true);
        Exception failure = cancelled ? new OperationCanceledException(ct) : new IOException("Signing failed.");
        _storage.GetPresignedUploadUrlAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<long>(),
            Arg.Any<IReadOnlyDictionary<string, string>>(),
            ct)
            .ThrowsAsync(failure);

        var thrown = await Record.ExceptionAsync(() => CreateHandler().HandleAsync(
            new CreateFileContentUploadUrlCommand(file.Id.Value, "text/plain", 7), ct));

        thrown.ShouldBeSameAs(failure);
        file.VersionId!.Value.ShouldBe("initial");
        file.Size!.Value.ShouldBe(4);
        _files.DidNotReceive().Update(file);
    }

    private static File CreateFile(string type, Guid ownerId, bool ready)
    {
        var file = File.Create(
            name: FileName.Create("original.txt").Value,
            type: FileType.FromName(type),
            userId: type == "Personal" ? UserId.Create(ownerId).Value : null).Value;
        if (ready)
        {
            file.CompleteUpload(
                contentType: FileContentType.Create("text/plain").Value,
                size: FileSize.Create(4).Value,
                versionId: FileVersionId.Create("initial").Value);
        }
        return file;
    }

    private CreateFileContentUploadUrlHandler CreateHandler()
    {
        return new CreateFileContentUploadUrlHandler(
            _files,
            new FileUploadUrlService(_storage, _scheduler, new FileVersionReconciliationOptions { CheckCount = 1 }),
            new FileAccessPolicy(_user));
    }
}
