using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Read.GetSelectOptions;

public sealed class GetFolderSelectOptionsHandlerTests
{
    [Theory(DisplayName = "Folder options handler should pass policy access to the repository when reading is allowed")]
    [InlineData(FileType.Personal, "file-manager.personal-files.read.own", true)]
    [InlineData(FileType.Personal, "file-manager.personal-files.read.all", false)]
    [InlineData(FileType.Avatar, "file-manager.avatars.read", false)]
    public async Task HandleAsync_Should_PassPolicyAccessToRepository_When_ReadingIsAllowed(
        FileType type, string permission, bool own)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();
        var currentUser = CreateCurrentUser(userId);
        currentUser.HasPermission(permission).Returns(true);
        var repository = Substitute.For<IFoldersReadRepository>();
        List<FolderSelectOptionReadModel> options = [new(Guid.NewGuid(), "Files")];
        var filter = new FoldersFilter(Search: "file", AllowedFileType: type);
        var limit = new LimitParameters(10);
        var expectedFilter = filter with
        {
            AllowedFileType = type,
            UserId = own ? userId : null
        };
        repository.GetSelectOptionsAsync(
            Arg.Any<FoldersFilter>(), limit, cancellationToken)
            .Returns(options);
        var handler = new GetFolderSelectOptionsHandler(
            repository,
            new FolderAccessPolicy(currentUser, new FileAccessPolicy(currentUser)));

        var result = await handler.HandleAsync(new GetFolderSelectOptionsQuery(filter, limit), cancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeSameAs(options);
        await repository.Received(1).GetSelectOptionsAsync(
            Arg.Is<FoldersFilter>(actual => actual.AllowedFileType == expectedFilter.AllowedFileType
                && actual.Search == expectedFilter.Search
                && actual.UserId == expectedFilter.UserId),
            limit,
            cancellationToken);
    }

    [Fact(DisplayName = "Folder options handler should reject caller when authentication is absent")]
    public async Task HandleAsync_Should_RejectCaller_When_AuthenticationIsAbsent()
    {
        var currentUser = CreateCurrentUser(Guid.NewGuid());
        currentUser.IsAuthenticated.Returns(false);
        var repository = Substitute.For<IFoldersReadRepository>();
        var handler = new GetFolderSelectOptionsHandler(
            repository,
            new FolderAccessPolicy(currentUser, new FileAccessPolicy(currentUser)));

        var result = await handler.HandleAsync(
            new GetFolderSelectOptionsQuery(new FoldersFilter(), new LimitParameters(20)),
            TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.Unauthorized, "A user account is required.");
        repository.ReceivedCalls().ShouldBeEmpty();
    }

    private static ICurrentUser CreateCurrentUser(Guid? userId)
    {
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.IsAuthenticated.Returns(true);
        currentUser.UserId.Returns(userId);
        return currentUser;
    }
}
