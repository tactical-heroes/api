using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;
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
        repository.GetContentsPageAsync(
            details.Id,
            details.AllowedFileType,
            details.UserId,
            pagination,
            sorting,
            ct)
            .Returns(expected);
        var handler = CreateHandler(repository, userId, permission);

        var result = await handler.HandleAsync(new GetFolderContentsQuery(details.Id, pagination, sorting), ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Folder.Id.ShouldBe(details.Id);
        result.Value.Folder.Name.ShouldBe(details.Name);
        result.Value.Folder.ParentId.ShouldBe(details.ParentId);
        result.Value.Folder.ParentName.ShouldBe(details.ParentName);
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
        var query = new GetFolderContentsQuery(details.Id, new PaginationParameters(), SortingParameters.None);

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

        return new GetFolderContentsHandler(repository, new FolderAccessPolicy(user, new FileAccessPolicy(user)));
    }
}
