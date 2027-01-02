using NSubstitute.ExceptionExtensions;

using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Messaging.Scheduling;
using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Models;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Options.FileVersionReconciliation;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreatePersonal;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Services;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Write.CreatePersonal;

public sealed class CreatePersonalFileHandlerTests
{
    private readonly IFilesRepository _files = Substitute.For<IFilesRepository>();
    private readonly IFoldersRepository _folders = Substitute.For<IFoldersRepository>();
    private readonly IFolderHierarchyLock _hierarchyLock = Substitute.For<IFolderHierarchyLock>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly Guid _userId = Guid.NewGuid();

    public CreatePersonalFileHandlerTests()
    {
        _currentUser.IsAuthenticated.Returns(true);
        _currentUser.UserId.Returns(_userId);
        _currentUser.HasPermission("file-manager.personal-files.create.own").Returns(true);
        _storage.UploadAsync(
            Arg.Any<string>(),
            Arg.Any<Stream>(),
            Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, string>>(),
            Arg.Any<CancellationToken>())
            .Returns(new FileUploadResult("initial-version"));
        _unitOfWork.ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task>>(),
            Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<CancellationToken, Task>>()(call.Arg<CancellationToken>()));
    }

    [Theory(DisplayName = "Personal file upload should save pending metadata before uploading when command is valid")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_SavePendingThenUploadThenSaveReady_When_CommandIsValid(bool hasFolder)
    {
        await using var content = new MemoryStream([1, 2, 3]);
        var command = CreateCommand(content);
        var folder = Folder.Create(
            FolderName.Create("Documents").Value,
            FileType.Personal,
            UserId.Create(_userId).Value)
            .Value;
        if (hasFolder)
        {
            command = command with { FolderId = folder.Id.Value };
            _folders.GetByIdAsync(folder.Id, Arg.Any<CancellationToken>()).Returns(folder);
        }

        List<string> steps = [];
        _unitOfWork.ExecuteInTransactionAsync(
            Arg.Any<Func<CancellationToken, Task>>(),
            Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                steps.Add("begin");
                await call.Arg<Func<CancellationToken, Task>>()(call.Arg<CancellationToken>());
                steps.Add("commit");
            });
        File? stagedFile = null;
        _files.When(repository => repository.Add(Arg.Any<File>())).Do(call =>
        {
            stagedFile = call.Arg<File>();
            stagedFile.Status.ShouldBe(FileStatus.PendingUpload);
            stagedFile.UserId.ShouldBe(UserId.Create(_userId).Value);
            stagedFile.FolderId.ShouldBe(hasFolder ? folder.Id : null);
            stagedFile.StorageKey.Value.ShouldBe($"personal/{_userId:D}/{stagedFile.Id.Value:D}");
            steps.Add("pending");
        });
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            steps.Add("save");
            return Task.CompletedTask;
        });
        _storage.UploadAsync(
            Arg.Any<string>(),
            content,
            "text/plain",
            Arg.Any<IReadOnlyDictionary<string, string>>(),
            Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                steps.Add("upload");
                return Task.FromResult(new FileUploadResult("initial-version"));
            });
        _files.When(repository => repository.Update(Arg.Any<File>())).Do(call =>
        {
            stagedFile.ShouldNotBeNull();
            var file = call.Arg<File>();
            file.ShouldBeSameAs(stagedFile);
            file.Status.ShouldBe(FileStatus.Ready);
            file.Size!.Value.ShouldBe(content.Length);
            file.ContentType!.Value.ShouldBe("text/plain");
            steps.Add("ready");
        });

        var result = await CreateHandler().HandleAsync(command, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        steps.ShouldBe(["begin", "pending", "save", "commit", "upload", "ready", "save"]);
        await _hierarchyLock.Received(hasFolder ? 1 : 0).AcquireAsync(TestContext.Current.CancellationToken);
        _folders.DidNotReceiveWithAnyArgs().Update(null!);
        content.CanRead.ShouldBeTrue();
    }

    [Theory(DisplayName = "Personal file upload should skip uploading when folder is unavailable")]
    [InlineData("missing")]
    [InlineData("foreign")]
    [InlineData("avatar")]
    public async Task HandleAsync_Should_ReturnNotFoundWithoutUploading_When_FolderIsUnavailable(string folderKind)
    {
        await using var content = new MemoryStream([1]);
        var folder = Folder.Create(
            FolderName.Create("Documents").Value,
            folderKind == "avatar" ? FileType.Avatar : FileType.Personal,
            folderKind == "avatar" ? null : UserId.Create(Guid.NewGuid()).Value)
            .Value;
        if (folderKind != "missing")
        {
            _folders.GetByIdAsync(folder.Id, Arg.Any<CancellationToken>()).Returns(folder);
        }

        var command = CreateCommand(content) with { FolderId = folder.Id.Value };

        var result = await CreateHandler().HandleAsync(command, TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Errors.Single().Message.ShouldBe("Folder was not found.");
        _files.DidNotReceiveWithAnyArgs().Add(null!);
        await _storage.DidNotReceiveWithAnyArgs()
            .UploadAsync(null!, null!, null!, null!, TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "Create personal file handler should reject input before saving when command is invalid")]
    [InlineData("metadata")]
    [InlineData("folder")]
    [InlineData("stream")]
    public async Task HandleAsync_Should_RejectInvalidInput_When_CommandIsInvalid(string invalidPart)
    {
        await using var content = new MemoryStream([1]);
        var command = CreateCommand(content);
        if (invalidPart == "metadata")
        {
            command = command with { Name = "../file", ContentType = "text/*", Size = 0 };
        }
        else if (invalidPart == "folder")
        {
            command = command with { FolderId = Guid.Empty };
        }
        else
        {
            content.Close();
        }

        var result = await CreateHandler().HandleAsync(command, TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        _files.DidNotReceiveWithAnyArgs().Add(null!);
        await _storage.DidNotReceiveWithAnyArgs()
            .UploadAsync(null!, null!, null!, null!, TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "Create personal file handler should reject the caller when user id is unavailable")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_ReturnUnauthorizedWithoutSaving_When_UserIdIsUnavailable(bool emptyUserId)
    {
        _currentUser.UserId.Returns(emptyUserId ? Guid.Empty : null);
        await using var content = new MemoryStream([1]);

        var result = await CreateHandler().HandleAsync(CreateCommand(content), TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.Unauthorized, "A user account is required.");
        _files.ReceivedCalls().ShouldBeEmpty();
        _folders.ReceivedCalls().ShouldBeEmpty();
        _storage.ReceivedCalls().ShouldBeEmpty();
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact(DisplayName = "Create personal file handler should not upload when save fails")]
    public async Task HandleAsync_Should_PropagateFailureWithoutUploading_When_SaveFails()
    {
        await using var content = new MemoryStream([1]);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("Save failed."));

        var exception = await Record.ExceptionAsync(() =>
            CreateHandler().HandleAsync(CreateCommand(content), TestContext.Current.CancellationToken));

        exception.ShouldBeOfType<IOException>();
        await _storage.DidNotReceiveWithAnyArgs()
            .UploadAsync(null!, null!, null!, null!, TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "Create personal file handler should not mark the file ready when upload fails")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_PropagateFailureWithoutCompleting_When_UploadFails(bool cancelled)
    {
        await using var content = new MemoryStream([1]);
        var cancellationToken = TestContext.Current.CancellationToken;
        Exception failure = cancelled
            ? new OperationCanceledException(cancellationToken)
            : new IOException("Upload failed.");
        _storage.UploadAsync(
            Arg.Any<string>(),
            content,
            Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, string>>(),
            cancellationToken)
            .ThrowsAsync(failure);

        var thrown = await Record.ExceptionAsync(
            () => CreateHandler().HandleAsync(CreateCommand(content), cancellationToken));

        thrown.ShouldBeSameAs(failure);
        await _unitOfWork.Received(1).SaveChangesAsync(cancellationToken);
        _files.DidNotReceiveWithAnyArgs().Update(null!);
        content.CanRead.ShouldBeTrue();
    }

    [Fact(DisplayName = "Personal file upload should propagate failure when ready save fails")]
    public async Task HandleAsync_Should_PropagateFailure_When_ReadySaveFails()
    {
        await using var content = new MemoryStream([1]);
        var saves = 0;
        var failure = new IOException("Ready save failed.");
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            ++saves == 2 ? Task.FromException(failure) : Task.CompletedTask);

        var thrown = await Record.ExceptionAsync(() =>
            CreateHandler().HandleAsync(CreateCommand(content), TestContext.Current.CancellationToken));

        thrown.ShouldBeSameAs(failure);
        saves.ShouldBe(2);
    }

    [Theory(DisplayName = "Personal file handler should deny creation when create permission is missing")]
    [InlineData("")]
    [InlineData("file-manager.personal-files.read.own")]
    [InlineData("file-manager.avatars.create")]
    public async Task HandleAsync_Should_DenyCreation_When_CreatePermissionIsMissing(string permission)
    {
        _currentUser.HasPermission("file-manager.personal-files.create.own").Returns(false);
        _currentUser.HasPermission(permission).Returns(true);
        await using var content = new MemoryStream([1]);

        var result = await CreateHandler().HandleAsync(CreateCommand(content), TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.Forbidden, "Access to create the file is denied.");
        _files.ReceivedCalls().ShouldBeEmpty();
        _storage.ReceivedCalls().ShouldBeEmpty();
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    private static CreatePersonalFileCommand CreateCommand(Stream content)
    {
        return new CreatePersonalFileCommand(
            "file.txt",
            "text/plain",
            content.Length,
            content,
            FolderId: null);
    }

    private CreatePersonalFileHandler CreateHandler()
    {
        var policy = new FileAccessPolicy(_currentUser);
        var service = new FileCreationService(
            filesRepository: _files,
            folderAccessService: new FolderAccessService(
                _folders,
                _hierarchyLock,
                new FolderAccessPolicy(_currentUser, policy)),
            fileStorage: _storage,
            unitOfWork: _unitOfWork,
            fileAccessPolicy: policy,
            fileUploadUrlService: new FileUploadUrlService(
                _storage, Substitute.For<IScheduler>(), new FileVersionReconciliationOptions()));
        return new CreatePersonalFileHandler(service, _currentUser);
    }
}
