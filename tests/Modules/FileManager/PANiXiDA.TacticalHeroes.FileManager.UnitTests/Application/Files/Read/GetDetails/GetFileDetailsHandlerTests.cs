using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDetails;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Read.GetDetails;

public sealed class GetFileDetailsHandlerTests
{
    [Theory(DisplayName = "File details handler should apply the read policy when type owner and permissions vary")]
    [InlineData(FileType.Personal, true, "file-manager.personal-files.read.own", true)]
    [InlineData(FileType.Personal, false, "file-manager.personal-files.read.own", false)]
    [InlineData(FileType.Personal, false, "file-manager.personal-files.read.all", true)]
    [InlineData(FileType.Personal, true, "file-manager.avatars.read", false)]
    [InlineData(FileType.Personal, true, "", false)]
    [InlineData(FileType.Avatar, false, "file-manager.avatars.read", true)]
    [InlineData(FileType.Avatar, false, "file-manager.personal-files.read.all", false)]
    public async Task HandleAsync_Should_ApplyReadPolicy_When_TypeOwnerAndPermissionsVary(
        FileType type, bool own, string permission, bool allowed)
    {
        var userId = Guid.NewGuid();
        var currentUser = CreateCurrentUser(userId);
        currentUser.HasPermission(permission).Returns(true);
        var file = new FileDetailsReadModel(
            Guid.NewGuid(),
            "file.txt",
            type,
            type == FileType.Personal ? own ? userId : Guid.NewGuid() : null,
            null,
            FileStatus.Ready,
            "text/plain",
            1024,
            VersionId: "initial");
        var repository = Substitute.For<IFilesReadRepository>();
        var cancellationToken = TestContext.Current.CancellationToken;
        repository.GetDetailsByIdAsync(file.Id, cancellationToken).Returns(file);
        var handler = new GetFileDetailsHandler(repository, new FileAccessPolicy(currentUser));

        var result = await handler.HandleAsync(new GetFileDetailsQuery(file.Id), cancellationToken);

        if (allowed)
        {
            result.IsSuccess.ShouldBeTrue();
            result.Value.ShouldBeSameAs(file);
        }
        else
        {
            result.ShouldHaveSingleError(ErrorType.NotFound, "File was not found.");
        }
        await repository.Received(1).GetDetailsByIdAsync(file.Id, cancellationToken);
    }

    [Fact(DisplayName = "File details handler should return not found when file is missing")]
    public async Task HandleAsync_Should_ReturnNotFound_When_FileIsMissing()
    {
        var currentUser = CreateCurrentUser(Guid.NewGuid());
        var repository = Substitute.For<IFilesReadRepository>();
        var handler = new GetFileDetailsHandler(repository, new FileAccessPolicy(currentUser));

        var result = await handler.HandleAsync(
            new GetFileDetailsQuery(Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.NotFound, "File was not found.");
    }

    private static ICurrentUser CreateCurrentUser(Guid? userId)
    {
        var user = Substitute.For<ICurrentUser>();
        user.UserId.Returns(userId);
        user.IsAuthenticated.Returns(true);
        return user;
    }
}
