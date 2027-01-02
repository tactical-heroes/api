using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsHandlerTests
{
    [Theory(DisplayName = "Folder contents should query the folder scope when read access is granted")]
    [InlineData(FileType.Personal, true, "file-manager.personal-files.read.own")]
    [InlineData(FileType.Personal, false, "file-manager.personal-files.read.all")]
    [InlineData(FileType.Avatar, false, "file-manager.avatars.read")]
    public async Task HandleAsync_Should_QueryFolderScope_When_ReadAccessIsGranted(
        FileType type, bool own, string permission)
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();
        var breadcrumbs = CreateBreadcrumbs(type, own ? userId : Guid.NewGuid());
        var details = breadcrumbs[^1];
        var pagination = new PaginationParameters(2, 5);
        var sorting = SortingParameters.Ascending(nameof(FolderContentItemReadModel.Name));
        var expected = PaginationResult<FolderContentItemReadModel>.Empty(pagination.PageNumber, pagination.PageSize);
        var repository = Substitute.For<IFoldersReadRepository>();
        repository.GetBreadcrumbsAsync(details.Id, ct).Returns(breadcrumbs);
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
        result.Value.Breadcrumbs.ShouldBe(breadcrumbs);
        result.Value.Contents.Items.ShouldBeEmpty();
        result.Value.Contents.PageNumber.ShouldBe(expected.PageNumber);
        result.Value.Contents.PageSize.ShouldBe(expected.PageSize);
        result.Value.Actions.ShouldBeEmpty();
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
        var breadcrumbs = CreateBreadcrumbs(
            scenario == "avatar" ? FileType.Avatar : FileType.Personal,
            scenario == "foreign" ? Guid.NewGuid() : userId);
        var details = breadcrumbs[^1];
        var repository = Substitute.For<IFoldersReadRepository>();
        repository.GetBreadcrumbsAsync(details.Id, ct)
            .Returns(scenario == "missing" ? [] : breadcrumbs);
        var handler = CreateHandler(repository, userId, permission);
        var query = new GetFolderContentsQuery(
            new FolderContentsFilter(details.Id),
            new PaginationParameters(),
            SortingParameters.None);

        var result = await handler.HandleAsync(query, ct);

        result.ShouldHaveSingleError(ErrorType.NotFound, "Folder was not found.");
        await repository.DidNotReceiveWithAnyArgs().GetContentsPageAsync(default!, default!, default!, ct);
    }

    [Theory(DisplayName = "Folder contents should hide the folder when the path is invalid")]
    [InlineData("wrong-folder")]
    [InlineData("missing-parent")]
    [InlineData("cycle")]
    public async Task HandleAsync_Should_HideFolder_When_ThePathIsInvalid(string scenario)
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();
        var breadcrumbs = CreateBreadcrumbs(FileType.Personal, userId);
        var folderId = breadcrumbs[^1].Id;
        var parent = breadcrumbs[0];
        breadcrumbs[0] = scenario switch
        {
            "missing-parent" => parent with { Id = Guid.NewGuid() },
            "cycle" => parent with { ParentId = folderId },
            _ => parent
        };
        var id = scenario == "wrong-folder" ? Guid.NewGuid() : folderId;
        var repository = Substitute.For<IFoldersReadRepository>();
        repository.GetBreadcrumbsAsync(id, ct).Returns(breadcrumbs);
        var handler = CreateHandler(repository, userId, "file-manager.personal-files.read.all");
        var query = new GetFolderContentsQuery(
            new FolderContentsFilter(id),
            new PaginationParameters(),
            SortingParameters.None);

        var result = await handler.HandleAsync(query, ct);

        result.ShouldHaveSingleError(ErrorType.NotFound, "Folder was not found.");
        await repository.DidNotReceiveWithAnyArgs().GetContentsPageAsync(default!, default!, default!, ct);
    }

    [Theory(DisplayName = "Root contents should pass the authorized scope when read permissions vary")]
    [InlineData("file-manager.personal-files.read.own", FileType.Personal, true, false)]
    [InlineData("file-manager.personal-files.read.own", FileType.Personal, true, true)]
    [InlineData("file-manager.personal-files.read.all", FileType.Personal, false, false)]
    [InlineData("file-manager.personal-files.read.all", FileType.Personal, false, true)]
    [InlineData("file-manager.avatars.read", FileType.Avatar, false, false)]
    public async Task HandleAsync_Should_PassAuthorizedScope_When_ReadPermissionsVary(
        string permission,
        FileType type,
        bool ownOnly,
        bool includeAvatars)
    {
        var ct = TestContext.Current.CancellationToken;
        var user = Substitute.For<ICurrentUser>();
        var userId = Guid.NewGuid();
        user.IsAuthenticated.Returns(true);
        user.UserId.Returns(userId);
        user.HasPermission(permission).Returns(true);
        user.HasPermission("file-manager.personal-files.create.own").Returns(true);
        if (includeAvatars)
        {
            user.HasPermission("file-manager.avatars.read").Returns(true);
        }

        var repository = Substitute.For<IFoldersReadRepository>();
        var pagination = new PaginationParameters();
        var sorting = SortingParameters.None;
        HashSet<FileType> allowedTypes = includeAvatars ? [type, FileType.Avatar] : [type];
        Guid? ownerId = ownOnly ? userId : null;
        var expected = PaginationResult<FolderContentItemReadModel>.Empty(pagination.PageNumber, pagination.PageSize);
        repository.GetContentsPageAsync(
            Arg.Is<FolderContentsFilter>(filter =>
                filter.FolderId == null
                    && filter.AllowedFileTypes != null
                    && filter.AllowedFileTypes.Length == allowedTypes.Count
                    && allowedTypes.SetEquals(filter.AllowedFileTypes)
                    && filter.UserId == ownerId),
            pagination,
            sorting,
            ct)
            .Returns(expected);
        var handler = CreateHandler(repository, user);
        var query = new GetFolderContentsQuery(new FolderContentsFilter(), pagination, sorting);

        var result = await handler.HandleAsync(query, ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Breadcrumbs.ShouldBeEmpty();
        await repository.DidNotReceiveWithAnyArgs().GetBreadcrumbsAsync(default, ct);
        result.Value.Contents.Items.ShouldBeEmpty();
        result.Value.Contents.TotalCount.ShouldBe(0);
        result.Value.Actions.ShouldBe([FileManagerAction.CreateFolder, FileManagerAction.UploadFile]);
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
        var handler = CreateHandler(repository, user);
        var query = new GetFolderContentsQuery(
            new FolderContentsFilter(),
            new PaginationParameters(),
            SortingParameters.None);

        var result = await handler.HandleAsync(query, ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Type.ShouldBe(expected);
        await repository.DidNotReceiveWithAnyArgs().GetContentsPageAsync(default!, default!, default!, ct);
    }

    private static List<FolderBreadcrumbReadModel> CreateBreadcrumbs(FileType type, Guid ownerId)
    {
        Guid? userId = type == FileType.Personal ? ownerId : null;
        var parentId = Guid.NewGuid();
        return
        [
            new FolderBreadcrumbReadModel(parentId, "Projects", null, type, userId, 1),
            new FolderBreadcrumbReadModel(Guid.NewGuid(), "Documents", parentId, type, userId, 0)
        ];
    }

    private static GetFolderContentsHandler CreateHandler(
        IFoldersReadRepository repository, Guid userId, string permission)
    {
        var user = Substitute.For<ICurrentUser>();
        user.IsAuthenticated.Returns(true);
        user.UserId.Returns(userId);
        user.HasPermission(permission).Returns(true);

        return CreateHandler(repository, user);
    }

    private static GetFolderContentsHandler CreateHandler(IFoldersReadRepository repository, ICurrentUser user)
    {
        var filePolicy = new FileAccessPolicy(user);
        return new GetFolderContentsHandler(
            foldersReadRepository: repository,
            folderAccessPolicy: new FolderAccessPolicy(user, filePolicy),
            fileManagerActions: new FileManagerActions(user, filePolicy));
    }
}
