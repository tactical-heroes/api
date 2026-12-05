using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetRootContents;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Read.GetRootContents;

public sealed class GetRootFolderContentsHandlerTests
{
    [Theory(DisplayName = "Root contents should pass the authorized scope when read permissions vary")]
    [InlineData("file-manager.personal-files.read.own", true, false, false)]
    [InlineData("file-manager.personal-files.read.all", true, false, true)]
    [InlineData("file-manager.avatars.read", false, true, false)]
    public async Task HandleAsync_Should_PassAuthorizedScope_When_ReadPermissionsVary(
        string permission,
        bool personal,
        bool avatars,
        bool allUsers)
    {
        var ct = TestContext.Current.CancellationToken;
        var user = Substitute.For<ICurrentUser>();
        var userId = Guid.NewGuid();
        user.IsAuthenticated.Returns(true);
        user.UserId.Returns(userId);
        user.HasPermission(permission).Returns(true);
        var repository = Substitute.For<IFoldersReadRepository>();
        var pagination = new PaginationParameters();
        var sorting = SortingParameters.None;
        var filter = new RootFolderContentsFilter(personal, avatars, allUsers ? null : userId);
        var expected = PaginationResult<FolderContentItemReadModel>.Empty(pagination.PageNumber, pagination.PageSize);
        repository.GetRootContentsPageAsync(filter, pagination, sorting, ct).Returns(expected);
        var handler = new GetRootFolderContentsHandler(
            foldersReadRepository: repository,
            folderAccessPolicy: new FolderAccessPolicy(user, new FileAccessPolicy(user)),
            currentUser: user);
        var query = new GetRootFolderContentsQuery(pagination, sorting);

        var result = await handler.HandleAsync(query, ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeSameAs(expected);
    }

    [Theory(DisplayName = "Root contents should reject access when the caller lacks identity or permission")]
    [InlineData(false, false, ErrorType.Unauthorized)]
    [InlineData(true, false, ErrorType.Unauthorized)]
    [InlineData(true, true, ErrorType.Forbidden)]
    public async Task HandleAsync_Should_RejectAccess_When_TheCallerLacksIdentityOrPermission(
        bool authenticated,
        bool hasUserId,
        ErrorType expected)
    {
        var ct = TestContext.Current.CancellationToken;
        var user = Substitute.For<ICurrentUser>();
        user.IsAuthenticated.Returns(authenticated);
        user.UserId.Returns(hasUserId ? Guid.NewGuid() : (Guid?)null);
        var repository = Substitute.For<IFoldersReadRepository>();
        var handler = new GetRootFolderContentsHandler(
            foldersReadRepository: repository,
            folderAccessPolicy: new FolderAccessPolicy(user, new FileAccessPolicy(user)),
            currentUser: user);
        var query = new GetRootFolderContentsQuery(new PaginationParameters(), SortingParameters.None);

        var result = await handler.HandleAsync(query, ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Type.ShouldBe(expected);
        await repository.DidNotReceiveWithAnyArgs().GetRootContentsPageAsync(default!, default!, default!, ct);
    }
}
