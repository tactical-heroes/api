using NSubstitute.ExceptionExtensions;

using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Storage;

using PANiXiDA.TacticalHeroes.Common.Authentication.Permissions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.Download;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Read.Download;

public sealed class DownloadFileHandlerTests
{
    [Fact(DisplayName = "Download should return a readable stream when the active version is available")]
    public async Task HandleAsync_Should_ReturnReadableStream_When_TheActiveVersionIsAvailable()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var file = CreateFile(ownerId);
        var repository = Substitute.For<IFilesRepository>();
        repository.GetByIdAsync(file.Id, ct).Returns(file);
        var storage = Substitute.For<IFileStorage>();
        await using var content = new MemoryStream([1, 2, 3]);
        storage.DownloadAsync(file.StorageKey.Value, "accepted", ct).Returns(content);
        var handler = CreateHandler(repository, storage, ownerId);

        var result = await handler.HandleAsync(new DownloadFileQuery(file.Id.Value), ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Content.ShouldBeSameAs(content);
        result.Value.Content.CanRead.ShouldBeTrue();
        result.Value.FileName.ShouldBe("report.txt");
        result.Value.ContentType.ShouldBe("text/plain");
    }

    [Fact(DisplayName = "Download should return not found when the active storage version is missing")]
    public async Task HandleAsync_Should_ReturnNotFound_When_TheActiveStorageVersionIsMissing()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var file = CreateFile(ownerId);
        var repository = Substitute.For<IFilesRepository>();
        repository.GetByIdAsync(file.Id, ct).Returns(file);
        var storage = Substitute.For<IFileStorage>();
        storage.DownloadAsync(file.StorageKey.Value, "accepted", ct).ThrowsAsync(new FileNotFoundException());
        var handler = CreateHandler(repository, storage, ownerId);

        var result = await handler.HandleAsync(new DownloadFileQuery(file.Id.Value), ct);

        result.ShouldHaveSingleError(ErrorType.NotFound, "File content was not found.");
        await storage.DidNotReceive().DownloadAsync(file.StorageKey.Value, ct);
    }

    private static File CreateFile(Guid ownerId)
    {
        var file = File.Create(
            name: FileName.Create("report.txt").Value,
            type: FileType.Personal,
            userId: UserId.Create(ownerId).Value).Value;
        file.CompleteUpload(
            contentType: FileContentType.Create("text/plain").Value,
            size: FileSize.Create(3).Value,
            versionId: FileVersionId.Create("accepted").Value);

        return file;
    }

    private static DownloadFileHandler CreateHandler(
        IFilesRepository repository,
        IFileStorage storage,
        Guid ownerId)
    {
        var user = Substitute.For<ICurrentUser>();
        user.IsAuthenticated.Returns(true);
        user.UserId.Returns(ownerId);
        user.HasPermission(Permissions.FileManager.PersonalFiles.ReadOwn.Code).Returns(true);

        return new DownloadFileHandler(new FileDownloadService(
            filesRepository: repository,
            fileStorage: storage,
            currentUser: user,
            fileAccessPolicy: new FileAccessPolicy(user)));
    }
}
