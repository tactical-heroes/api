using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Folders.Read.GetContents;

public sealed class GetContentsEndpointTests(FunctionalTestFixture fixture) : FunctionalTestBase(fixture)
{
    private const string ReadOwn = "file-manager.personal-files.read.own";
    private const string ReadAll = "file-manager.personal-files.read.all";
    private const string ReadAvatars = "file-manager.avatars.read";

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

        using var firstResponse = await SendAsync(user.Value, permissions, "?pageSize=1&fields=Name:desc");
        using var nextResponse = await SendAsync(user.Value, permissions, "?pageNumber=2&pageSize=1&fields=Name:desc");
        using var fullResponse = await SendAsync(user.Value, permissions, "?pageSize=10&fields=Name:desc");

        firstResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        nextResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        fullResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var first = await ReadAsync(firstResponse, ct);
        var next = await ReadAsync(nextResponse, ct);
        var full = await ReadAsync(fullResponse, ct);
        first.Folder.ShouldBeNull();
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
    [InlineData(true, ReadOwn, "?pageSize=201", HttpStatusCode.BadRequest)]
    [InlineData(true, ReadOwn, "?folderId=invalid", HttpStatusCode.BadRequest)]
    [InlineData(true, ReadOwn, "?folderId=00000000-0000-0000-0000-000000000000", HttpStatusCode.BadRequest)]
    [InlineData(true, ReadOwn, "?fields=TypeDisplayName:asc", HttpStatusCode.BadRequest)]
    public async Task HandleAsync_Should_RejectRequests_When_AccessOrQueryIsInvalid(
        bool authenticated,
        string permissions,
        string query,
        HttpStatusCode expected)
    {
        Guid? userId = authenticated ? Guid.NewGuid() : null;

        using var response = await SendAsync(userId, permissions, query);

        response.StatusCode.ShouldBe(expected);
    }

    [Theory(DisplayName = "Contents should check the requested folder when a folder id is supplied")]
    [InlineData(true, HttpStatusCode.OK)]
    [InlineData(false, HttpStatusCode.NotFound)]
    public async Task HandleAsync_Should_CheckRequestedFolder_When_AFolderIdIsSupplied(
        bool own,
        HttpStatusCode expected)
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();
        var owner = UserId.Create(own ? userId : Guid.NewGuid()).Value;
        var folder = CreateFolder("Documents", FileType.Personal, owner);
        var child = folder.CreateChild(FolderName.Create("Notes").Value);
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.AddRange(folder, child);
        await db.SaveChangesAsync(ct);

        using var response = await SendAsync(userId, ReadOwn, $"?folderId={folder.Id.Value}");

        response.StatusCode.ShouldBe(expected);
        if (expected == HttpStatusCode.OK)
        {
            var result = await ReadAsync(response, ct);
            var context = result.Folder;
            context.ShouldNotBeNull();
            context.Id.ShouldBe(folder.Id.Value);
            result.Contents.Items.ShouldHaveSingleItem().Id.ShouldBe(child.Id.Value);
        }
    }

    private static Folder CreateFolder(string name, FileType type, UserId? userId)
    {
        return Folder.Create(name: FolderName.Create(name).Value, allowedFileType: type, userId: userId).Value;
    }

    private static File CreateFile(string name, FileType type, UserId? userId)
    {
        return File.Create(name: FileName.Create(name).Value, type: type, userId: userId).Value;
    }

    private static async Task<GetFolderContentsResponse> ReadAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var contents = await response.Content.ReadFromJsonAsync<GetFolderContentsResponse>(
            TestJsonSerializerOptions.Web, cancellationToken);
        contents.ShouldNotBeNull();
        return contents;
    }

    private async Task<HttpResponseMessage> SendAsync(Guid? userId, string permissions, string query)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/folders/contents{query}");
        if (userId is { } caller)
        {
            request.Headers.Add(TestAuthenticationHandler.UserIdHeader, caller.ToString());
        }

        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permissions);
        return await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
