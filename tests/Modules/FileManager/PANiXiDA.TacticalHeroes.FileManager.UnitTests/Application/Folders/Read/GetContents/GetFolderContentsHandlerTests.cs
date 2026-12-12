using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;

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
        var details = CreateFolderDetails(type, own ? userId : Guid.NewGuid());
        var pagination = new PaginationParameters(2, 5);
        var sorting = SortingParameters.Ascending(nameof(FolderContentItemReadModel.Name));
        var expected = PaginationResult<FolderContentItemReadModel>.Empty(pagination.PageNumber, pagination.PageSize);
        var repository = Substitute.For<IFoldersReadRepository>();
        repository.GetDetailsByIdAsync(details.Id, ct).Returns(details);
        var allowedTypes = new[] { details.AllowedFileType };
        repository.GetContentsPageAsync(
            Arg.Is<FolderContentsFilter>(filter =>
                filter.FolderId == details.Id
                    && filter.AllowedFileTypes != null
                    && filter.AllowedFileTypes.SequenceEqual(allowedTypes)
                    && filter.UserId == details.UserId),
            pagination,
            sorting,
            ct)
            .Returns(expected);
        var handler = CreateHandler(repository, userId, permission);

        var query = new GetFolderContentsQuery(new FolderContentsFilter(details.Id), pagination, sorting);

        var result = await handler.HandleAsync(query, ct);

        result.IsSuccess.ShouldBeTrue();
        var folder = result.Value.Folder;
        folder.ShouldNotBeNull();
        folder.Id.ShouldBe(details.Id);
        folder.Name.ShouldBe(details.Name);
        folder.ParentId.ShouldBe(details.ParentId);
        folder.ParentName.ShouldBe(details.ParentName);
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
        var details = CreateFolderDetails(
            scenario == "avatar" ? "Avatar" : "Personal",
            scenario == "foreign" ? Guid.NewGuid() : userId);
        var repository = Substitute.For<IFoldersReadRepository>();
        if (scenario != "missing")
        {
            repository.GetDetailsByIdAsync(details.Id, ct).Returns(details);
        }
        var handler = CreateHandler(repository, userId, permission);
        var query = new GetFolderContentsQuery(
            new FolderContentsFilter(details.Id),
            new PaginationParameters(),
            SortingParameters.None);

        var result = await handler.HandleAsync(query, ct);

        result.ShouldHaveSingleError(ErrorType.NotFound, "Folder was not found.");
        await repository.DidNotReceiveWithAnyArgs().GetContentsPageAsync(default!, default!, default!, ct);
    }

    [Theory(DisplayName = "Root contents should pass the authorized scope when read permissions vary")]
    [InlineData("file-manager.personal-files.read.own", "Personal", true, false)]
    [InlineData("file-manager.personal-files.read.own", "Personal", true, true)]
    [InlineData("file-manager.personal-files.read.all", "Personal", false, false)]
    [InlineData("file-manager.personal-files.read.all", "Personal", false, true)]
    [InlineData("file-manager.avatars.read", "Avatar", false, false)]
    public async Task HandleAsync_Should_PassAuthorizedScope_When_ReadPermissionsVary(
        string permission,
        string type,
        bool ownOnly,
        bool includeAvatars)
    {
        var ct = TestContext.Current.CancellationToken;
        var user = Substitute.For<ICurrentUser>();
        var userId = Guid.NewGuid();
        user.IsAuthenticated.Returns(true);
        user.UserId.Returns(userId);
        user.HasPermission(permission).Returns(true);
        if (includeAvatars)
        {
            user.HasPermission("file-manager.avatars.read").Returns(true);
        }

        var repository = Substitute.For<IFoldersReadRepository>();
        var pagination = new PaginationParameters();
        var sorting = SortingParameters.None;
        string[] allowedTypes = includeAvatars ? [type, "Avatar"] : [type];
        Guid? ownerId = ownOnly ? userId : null;
        var expected = PaginationResult<FolderContentItemReadModel>.Empty(pagination.PageNumber, pagination.PageSize);
        repository.GetContentsPageAsync(
            Arg.Is<FolderContentsFilter>(filter =>
                filter.FolderId == null
                    && filter.AllowedFileTypes != null
                    && filter.AllowedFileTypes.SequenceEqual(allowedTypes)
                    && filter.UserId == ownerId),
            pagination,
            sorting,
            ct)
            .Returns(expected);
        var handler = new GetFolderContentsHandler(
            foldersReadRepository: repository,
            folderAccessPolicy: new FolderAccessPolicy(user, new FileAccessPolicy(user)));
        var query = new GetFolderContentsQuery(new FolderContentsFilter(), pagination, sorting);

        var result = await handler.HandleAsync(query, ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Folder.ShouldBeNull();
        result.Value.Contents.ShouldBeSameAs(expected);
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
        var handler = new GetFolderContentsHandler(
            foldersReadRepository: repository,
            folderAccessPolicy: new FolderAccessPolicy(user, new FileAccessPolicy(user)));
        var query = new GetFolderContentsQuery(
            new FolderContentsFilter(),
            new PaginationParameters(),
            SortingParameters.None);

        var result = await handler.HandleAsync(query, ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Type.ShouldBe(expected);
        await repository.DidNotReceiveWithAnyArgs().GetContentsPageAsync(default!, default!, default!, ct);
    }

    private static FolderDetailsReadModel CreateFolderDetails(string type, Guid ownerId)
    {
        return new FolderDetailsReadModel(
            Id: Guid.NewGuid(),
            Name: "Documents",
            AllowedFileType: type,
            UserId: type == "Personal" ? ownerId : null,
            ParentId: Guid.NewGuid(),
            ParentName: "Projects");
    }

    private static GetFolderContentsHandler CreateHandler(
        IFoldersReadRepository repository, Guid userId, string permission)
    {
        var user = Substitute.For<ICurrentUser>();
        user.IsAuthenticated.Returns(true);
        user.UserId.Returns(userId);
        user.HasPermission(permission).Returns(true);

        return new GetFolderContentsHandler(
            foldersReadRepository: repository,
            folderAccessPolicy: new FolderAccessPolicy(user, new FileAccessPolicy(user)));
    }
}
