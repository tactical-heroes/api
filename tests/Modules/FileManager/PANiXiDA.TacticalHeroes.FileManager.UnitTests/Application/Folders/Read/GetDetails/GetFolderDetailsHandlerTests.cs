using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Read.GetDetails;

public sealed class GetFolderDetailsHandlerTests
{
    [Theory(DisplayName = "Folder details handler should apply the read policy when type owner and permissions vary")]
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
        var folder = new FolderDetailsReadModel(
            Guid.NewGuid(),
            "Documents",
            type,
            type.ToDomain().DisplayName,
            type == FileType.Personal ? own ? userId : Guid.NewGuid() : null,
            Guid.NewGuid(),
            "Parent",
            HasContents: false);
        var repository = Substitute.For<IFoldersReadRepository>();
        var cancellationToken = TestContext.Current.CancellationToken;
        repository.GetDetailsByIdAsync(folder.Id, cancellationToken).Returns(folder);
        var handler = CreateHandler(repository, currentUser);

        var result = await handler.HandleAsync(new GetFolderDetailsQuery(folder.Id), cancellationToken);

        if (allowed)
        {
            result.IsSuccess.ShouldBeTrue();
            result.Value.Folder.ShouldBeSameAs(folder);
            result.Value.Actions.ShouldBeEmpty();
        }
        else
        {
            result.ShouldHaveSingleError(ErrorType.NotFound, "Folder was not found.");
        }
        await repository.Received(1).GetDetailsByIdAsync(folder.Id, cancellationToken);
    }

    [Fact(DisplayName = "Folder details handler should return not found when folder is missing")]
    public async Task HandleAsync_Should_ReturnNotFound_When_FolderIsMissing()
    {
        var currentUser = CreateCurrentUser(Guid.NewGuid());
        var repository = Substitute.For<IFoldersReadRepository>();
        var handler = CreateHandler(repository, currentUser);

        var result = await handler.HandleAsync(
            new GetFolderDetailsQuery(Guid.NewGuid()),
            TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.NotFound, "Folder was not found.");
    }

    private static ICurrentUser CreateCurrentUser(Guid? userId)
    {
        var user = Substitute.For<ICurrentUser>();
        user.UserId.Returns(userId);
        user.IsAuthenticated.Returns(true);
        return user;
    }

    private static GetFolderDetailsHandler CreateHandler(IFoldersReadRepository repository, ICurrentUser currentUser)
    {
        var filePolicy = new FileAccessPolicy(currentUser);
        return new GetFolderDetailsHandler(
            repository,
            new FolderAccessPolicy(currentUser, filePolicy),
            new FileManagerActions(currentUser, filePolicy));
    }
}
