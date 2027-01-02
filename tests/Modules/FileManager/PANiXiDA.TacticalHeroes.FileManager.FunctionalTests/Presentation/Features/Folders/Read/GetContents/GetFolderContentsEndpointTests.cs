using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

using AppFileType = PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations.FileType;
using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Folders.Read.GetContents;

public sealed class GetFolderContentsEndpointTests(FunctionalTestFixture fixture) : FunctionalTestBase(fixture)
{
    private const string ReadOwn = "file-manager.personal-files.read.own";
    private const string ReadAll = "file-manager.personal-files.read.all";
    private const string ReadAvatars = "file-manager.avatars.read";

    [Fact(DisplayName = "Folder contents should sort folders first when both folders and files are present")]
    public async Task HandleAsync_Should_SortFoldersFirst_When_BothFoldersAndFilesArePresent()
    {
        var ct = TestContext.Current.CancellationToken;
        const string ManageOwn = ReadOwn
            + ",file-manager.personal-files.create.own"
            + ",file-manager.personal-files.update.own"
            + ",file-manager.personal-files.delete.own";
        var ownerId = Guid.NewGuid();
        var root = CreateFolder(FileType.Personal, ownerId);
        var parent = root.CreateChild(FolderName.Create("Work").Value);
        var folder = parent.CreateChild(FolderName.Create("Project").Value);
        var first = folder.CreateChild(FolderName.Create("Alpha").Value);
        var last = folder.CreateChild(FolderName.Create("Gamma").Value);
        var file = File.Create(
            name: FileName.Create("Zulu.txt").Value,
            type: FileType.Personal,
            userId: folder.UserId).Value;
        file.MoveTo(folder).IsSuccess.ShouldBeTrue();
        var completed = file.CompleteUpload(
            contentType: FileContentType.Create("text/plain").Value,
            size: FileSize.Create(3).Value,
            versionId: FileVersionId.Create("accepted").Value);
        completed.IsSuccess.ShouldBeTrue();
        var otherFile = File.Create(
            name: FileName.Create("Beta.txt").Value,
            type: FileType.Personal,
            userId: folder.UserId).Value;
        otherFile.MoveTo(folder).IsSuccess.ShouldBeTrue();
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.AddRange(root, parent, folder, first, last, file, otherFile);
        await db.SaveChangesAsync(ct);

        using var response = await SendAsync(
            id: folder.Id.Value,
            userId: ownerId,
            permission: ManageOwn,
            query: "?pageSize=3&fields=Type:asc&fields=Name:desc");
        using var nextResponse = await SendAsync(
            id: folder.Id.Value,
            userId: ownerId,
            permission: ManageOwn,
            query: "?pageNumber=2&pageSize=3&fields=Type:asc&fields=Name:desc");
        using var legacyRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/folders/{folder.Id.Value}/contents");
        legacyRequest.Headers.Add(TestAuthenticationHandler.UserIdHeader, ownerId.ToString());
        legacyRequest.Headers.Add(TestAuthenticationHandler.PermissionsHeader, ReadOwn);
        using var legacyResponse = await Fixture.Client.SendAsync(legacyRequest, ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        legacyResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var contents = await ReadContentsAsync(response, ct);
        FolderBreadcrumbResponse[] expectedPath =
        [
            new(root.Id.Value, "Documents"),
            new(parent.Id.Value, "Work"),
            new(folder.Id.Value, "Project")
        ];
        contents.Breadcrumbs.ShouldBe(expectedPath);
        contents.Actions.ShouldBe([FileManagerAction.CreateFolder, FileManagerAction.UploadFile]);
        var typeOption = contents.TypeOptions.ShouldHaveSingleItem();
        typeOption.Code.ShouldBe("Personal");
        typeOption.OwnerRequired.ShouldBeTrue();
        typeOption.OwnerSelection.ShouldBe(FileOwnerSelection.Fixed);
        typeOption.OwnerId.ShouldBe(ownerId);
        var page = contents.Contents;
        page.TotalCount.ShouldBe(4);
        page.TotalPages.ShouldBe(2);
        page.PageNumber.ShouldBe(1);
        page.PageSize.ShouldBe(3);
        page.HasNextPage.ShouldBeTrue();
        page.Items.Select(item => item.Id).ShouldBe([last.Id.Value, first.Id.Value, file.Id.Value]);
        page.Items.Select(item => item.IsFolder).ShouldBe([true, true, false]);
        page.Items.Select(item => item.TypeDisplayName).ShouldBe(["Личный", "Личный", "Личный"]);
        var fileEntry = page.Items[2];
        fileEntry.Type.ShouldBe(AppFileType.Personal.ToString());
        fileEntry.ContentType.ShouldBe("text/plain");
        fileEntry.Size.ShouldBe(3);
        fileEntry.Actions.ShouldBe(
            [FileManagerAction.Rename, FileManagerAction.Move, FileManagerAction.ReplaceContent,
                FileManagerAction.Delete, FileManagerAction.Download]);
        page.Items[0].Actions.ShouldBe([FileManagerAction.Rename, FileManagerAction.Move, FileManagerAction.Delete]);
        nextResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var nextContents = await ReadContentsAsync(nextResponse, ct);
        nextContents.Breadcrumbs.ShouldBe(expectedPath);
        var nextPage = nextContents.Contents;
        nextPage.HasPreviousPage.ShouldBeTrue();
        nextPage.HasNextPage.ShouldBeFalse();
        var nextFileEntry = nextPage.Items.ShouldHaveSingleItem();
        nextFileEntry.Id.ShouldBe(otherFile.Id.Value);
        nextFileEntry.IsFolder.ShouldBeFalse();
        nextFileEntry.Actions.ShouldBe([FileManagerAction.Rename, FileManagerAction.Move, FileManagerAction.Delete]);
    }

    [Theory(DisplayName = "Folder contents should apply the read policy when type or ownership varies")]
    [InlineData("Personal", true, ReadOwn, HttpStatusCode.OK)]
    [InlineData("Personal", false, ReadOwn, HttpStatusCode.NotFound)]
    [InlineData("Personal", false, ReadAll, HttpStatusCode.OK)]
    [InlineData("Avatar", false, ReadOwn, HttpStatusCode.NotFound)]
    [InlineData("Avatar", false, ReadAvatars, HttpStatusCode.OK)]
    public async Task HandleAsync_Should_ApplyReadPolicy_When_TypeOrOwnershipVaries(
        string type,
        bool own,
        string permission,
        HttpStatusCode expected)
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();
        var folder = CreateFolder(FileType.FromName(type), own ? userId : Guid.NewGuid());
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.Add(folder);
        await db.SaveChangesAsync(ct);

        using var response = await SendAsync(folder.Id.Value, userId, permission);

        response.StatusCode.ShouldBe(expected);
        if (expected == HttpStatusCode.OK)
        {
            var contents = await ReadContentsAsync(response, ct);
            var current = contents.Breadcrumbs.ShouldHaveSingleItem();
            current.Id.ShouldBe(folder.Id.Value);
            current.Name.ShouldBe(folder.Name.Value);
            contents.Contents.TotalCount.ShouldBe(0);
            contents.Contents.Items.ShouldBeEmpty();
        }
    }

    [Fact(DisplayName = "Folder contents should hide the path when an ancestor has been deleted")]
    public async Task HandleAsync_Should_HidePath_When_AnAncestorHasBeenDeleted()
    {
        var ct = TestContext.Current.CancellationToken;
        var owner = Guid.NewGuid();
        var root = CreateFolder(FileType.Personal, owner);
        var parent = root.CreateChild(FolderName.Create("Work").Value);
        var current = parent.CreateChild(FolderName.Create("Project").Value);
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.AddRange(root, parent, current);
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
        var stored = await db.Set<Folder>().SingleAsync(folder => folder.Id == parent.Id, ct);
        db.Remove(stored);
        await db.SaveChangesAsync(ct);
        var child = await db.Set<Folder>().AsNoTracking().SingleAsync(folder => folder.Id == current.Id, ct);
        child.ParentId.ShouldBe(parent.Id);

        using var response = await SendAsync(current.Id.Value, owner, ReadOwn);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory(DisplayName = "Folder contents should reject requests when the caller folder or paging is invalid")]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("missing", HttpStatusCode.NotFound)]
    [InlineData("empty-id", HttpStatusCode.BadRequest)]
    [InlineData("page-size", HttpStatusCode.BadRequest)]
    public async Task HandleAsync_Should_RejectRequests_When_TheCallerFolderOrPagingIsInvalid(
        string scenario,
        HttpStatusCode expected)
    {
        var id = scenario == "empty-id" ? Guid.Empty : Guid.NewGuid();
        Guid? userId = scenario == "anonymous" ? null : Guid.NewGuid();
        var query = scenario == "page-size" ? "?pageSize=201" : "";

        using var response = await SendAsync(id: id, userId: userId, permission: ReadAll, query: query);

        response.StatusCode.ShouldBe(expected);
    }

    [Theory(DisplayName = "Root contents should scope the page when read permissions vary")]
    [InlineData(ReadOwn, true, false, false)]
    [InlineData(ReadAll, true, true, false)]
    [InlineData(ReadAvatars, false, false, true)]
    [InlineData(ReadOwn + "," + ReadAvatars, true, false, true)]
    [InlineData(ReadAll + "," + ReadAvatars, true, true, true)]
    public async Task HandleAsync_Should_ScopePage_When_ReadPermissionsVary(
        string permissions,
        bool includeOwn,
        bool includeOther,
        bool includeAvatars)
    {
        var ct = TestContext.Current.CancellationToken;
        var user = UserId.Create(Guid.NewGuid()).Value;
        var otherUser = UserId.Create(Guid.NewGuid()).Value;
        var ownFolder = CreateFolder("Zulu", FileType.Personal, user);
        var otherFolder = CreateFolder("Mike", FileType.Personal, otherUser);
        var avatarFolder = CreateFolder("Alpha", FileType.Avatar, userId: null);
        var ownFile = CreateFile("Zebra.txt", FileType.Personal, user);
        var otherFile = CreateFile("Map.txt", FileType.Personal, otherUser);
        var avatarFile = CreateFile("Avatar.webp", FileType.Avatar, userId: null);
        var nestedFolder = ownFolder.CreateChild(FolderName.Create("ZZZ").Value);
        var nestedFile = CreateFile("ZZZ.txt", FileType.Personal, user);
        nestedFile.MoveTo(ownFolder).IsSuccess.ShouldBeTrue();
        (bool Include, Guid Id, Guid? UserId, bool IsFolder)[] entries =
        [
            (includeOwn, ownFolder.Id.Value, user.Value, true),
            (includeOther, otherFolder.Id.Value, otherUser.Value, true),
            (includeAvatars, avatarFolder.Id.Value, null, true),
            (includeOwn, ownFile.Id.Value, user.Value, false),
            (includeOther, otherFile.Id.Value, otherUser.Value, false),
            (includeAvatars, avatarFile.Id.Value, null, false)
        ];
        var expected = entries.Where(item => item.Include).ToArray();
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.AddRange(ownFolder, otherFolder, avatarFolder, ownFile, otherFile, avatarFile, nestedFolder, nestedFile);
        await db.SaveChangesAsync(ct);

        using var firstResponse = await SendAsync(
            id: null,
            userId: user.Value,
            permission: permissions,
            query: "?pageSize=1&fields=Name:desc");
        using var nextResponse = await SendAsync(
            id: null,
            userId: user.Value,
            permission: permissions,
            query: "?pageNumber=2&pageSize=1&fields=Name:desc");
        using var fullResponse = await SendAsync(
            id: null,
            userId: user.Value,
            permission: permissions,
            query: "?pageSize=10&fields=Name:desc");

        firstResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        nextResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        fullResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var first = await ReadContentsAsync(firstResponse, ct);
        var next = await ReadContentsAsync(nextResponse, ct);
        var full = await ReadContentsAsync(fullResponse, ct);
        first.Breadcrumbs.ShouldBeEmpty();
        first.Contents.TotalCount.ShouldBe(expected.Length);
        first.Contents.Items.ShouldHaveSingleItem().Id.ShouldBe(expected[0].Id);
        next.Contents.TotalCount.ShouldBe(expected.Length);
        next.Contents.PageNumber.ShouldBe(2);
        next.Contents.Items.ShouldHaveSingleItem().Id.ShouldBe(expected[1].Id);
        full.Contents.TotalCount.ShouldBe(expected.Length);
        full.Contents.Items.Select(item => (item.Id, item.UserId, item.IsFolder))
            .ShouldBe(expected.Select(item => (item.Id, item.UserId, item.IsFolder)));
    }

    [Theory(DisplayName = "Root contents should reject requests when access or query is invalid")]
    [InlineData(false, ReadOwn, "", HttpStatusCode.Unauthorized)]
    [InlineData(true, "", "", HttpStatusCode.Forbidden)]
    [InlineData(true, ReadOwn, "?folderId=invalid", HttpStatusCode.BadRequest)]
    [InlineData(true, ReadOwn, "?fields=TypeDisplayName:asc", HttpStatusCode.BadRequest)]
    public async Task HandleAsync_Should_RejectRequests_When_AccessOrQueryIsInvalid(
        bool authenticated,
        string permissions,
        string query,
        HttpStatusCode expected)
    {
        Guid? userId = authenticated ? Guid.NewGuid() : null;

        using var response = await SendAsync(id: null, userId: userId, permission: permissions, query: query);

        response.StatusCode.ShouldBe(expected);
    }

    private static Folder CreateFolder(FileType type, Guid ownerId)
    {
        return Folder.Create(
            name: FolderName.Create("Documents").Value,
            allowedFileType: type,
            userId: type == FileType.Personal ? UserId.Create(ownerId).Value : null).Value;
    }

    private static Folder CreateFolder(string name, FileType type, UserId? userId)
    {
        return Folder.Create(name: FolderName.Create(name).Value, allowedFileType: type, userId: userId).Value;
    }

    private static File CreateFile(string name, FileType type, UserId? userId)
    {
        return File.Create(name: FileName.Create(name).Value, type: type, userId: userId).Value;
    }

    private static async Task<GetFolderContentsResponse> ReadContentsAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var contents = await response.Content.ReadFromJsonAsync<GetFolderContentsResponse>(
            TestJsonSerializerOptions.Web, cancellationToken);
        contents.ShouldNotBeNull();
        return contents;
    }

    private async Task<HttpResponseMessage> SendAsync(Guid? id, Guid? userId, string permission, string query = "")
    {
        if (id is { } folderId)
        {
            var separator = query.Length == 0 ? "?" : "&";
            query = $"{query}{separator}folderId={folderId}";
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/folders/contents{query}");
        if (userId is { } caller)
        {
            request.Headers.Add(TestAuthenticationHandler.UserIdHeader, caller.ToString());
        }

        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permission);
        return await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
