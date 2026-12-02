using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsHandlerTests
{
    [Theory(DisplayName = "Folder contents should query the folder scope when read access is granted")]
    [InlineData("Personal", true, "file-manager.personal-files.read.own")]
    [InlineData("Personal", false, "file-manager.personal-files.read.all")]
    [InlineData("Avatar", false, "file-manager.avatars.read")]
    public async Task HandleAsync_Should_QueryFolderScope_When_ReadAccessIsGranted(
        string type, bool own, string permission)
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();
        var scope = CreateFolderScope(type, own ? userId : Guid.NewGuid());
        var pagination = new PaginationParameters(2, 5);
        var sorting = SortingParameters.Ascending(nameof(FolderContentItemReadModel.Name));
        var expected = PaginationResult<FolderContentItemReadModel>.Empty(pagination.PageNumber, pagination.PageSize);
        var repository = Substitute.For<IFoldersReadRepository>();
        repository.GetContentsScopeAsync(scope.Folder.Id, ct).Returns(scope);
        repository.GetContentsPageAsync(
            scope.Folder.Id,
            scope.AllowedFileType,
            scope.UserId,
            pagination,
            sorting,
            ct)
            .Returns(expected);
        var handler = CreateHandler(repository, userId, permission);

        var result = await handler.HandleAsync(new GetFolderContentsQuery(scope.Folder.Id, pagination, sorting), ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Folder.ShouldBeSameAs(scope.Folder);
        result.Value.Contents.ShouldBeSameAs(expected);
    }

    [Theory(DisplayName = "Folder contents should hide the folder when the folder is unavailable")]
    [InlineData("missing", "file-manager.personal-files.read.all")]
    [InlineData("foreign", "file-manager.personal-files.read.own")]
    [InlineData("avatar", "file-manager.personal-files.read.all")]
    [InlineData("own", "file-manager.avatars.read")]
    public async Task HandleAsync_Should_HideFolder_When_TheFolderIsUnavailable(string scenario, string permission)
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();
        var scope = CreateFolderScope(
            scenario == "avatar" ? "Avatar" : "Personal",
            scenario == "foreign" ? Guid.NewGuid() : userId);
        var repository = Substitute.For<IFoldersReadRepository>();
        if (scenario != "missing")
        {
            repository.GetContentsScopeAsync(scope.Folder.Id, ct).Returns(scope);
        }
        var handler = CreateHandler(repository, userId, permission);
        var query = new GetFolderContentsQuery(scope.Folder.Id, new PaginationParameters(), SortingParameters.None);

        var result = await handler.HandleAsync(query, ct);

        result.ShouldHaveSingleError(ErrorType.NotFound, "Folder was not found.");
        await repository.DidNotReceiveWithAnyArgs().GetContentsPageAsync(
            default,
            default!,
            default,
            default!,
            default!,
            ct);
    }

    private static FolderScopeReadModel CreateFolderScope(string type, Guid ownerId)
    {
        var folder = new FolderContextReadModel(
            Id: Guid.NewGuid(),
            Name: "Documents",
            ParentId: null,
            ParentName: null);

        return new FolderScopeReadModel(
            Folder: folder,
            AllowedFileType: type,
            UserId: type == "Personal" ? ownerId : null);
    }

    private static GetFolderContentsHandler CreateHandler(
        IFoldersReadRepository repository, Guid userId, string permission)
    {
        var user = Substitute.For<ICurrentUser>();
        user.IsAuthenticated.Returns(true);
        user.UserId.Returns(userId);
        user.HasPermission(permission).Returns(true);

        return new GetFolderContentsHandler(repository, new FolderAccessPolicy(user, new FileAccessPolicy(user)));
    }
}
