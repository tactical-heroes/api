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

public sealed class GetFolderContentsEndpointTests(FunctionalTestFixture fixture) : FunctionalTestBase(fixture)
{
    private const string ReadOwn = "file-manager.personal-files.read.own";
    private const string ReadAll = "file-manager.personal-files.read.all";
    private const string ReadAvatars = "file-manager.avatars.read";

    [Fact(DisplayName = "Folder contents should sort folders first when both folders and files are present")]
    public async Task HandleAsync_Should_SortFoldersFirst_When_BothFoldersAndFilesArePresent()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var parent = CreateFolder(FileType.Personal, ownerId);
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
        db.AddRange(parent, folder, first, last, file, otherFile);
        await db.SaveChangesAsync(ct);

        using var response = await SendAsync(
            id: folder.Id.Value,
            userId: ownerId,
            permission: ReadOwn,
            query: "?pageSize=3&fields=Type:asc&fields=Name:desc");
        using var nextResponse = await SendAsync(
            id: folder.Id.Value,
            userId: ownerId,
            permission: ReadOwn,
            query: "?pageNumber=2&pageSize=3&fields=Type:asc&fields=Name:desc");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var contents = await ReadContentsAsync(response, ct);
        var context = contents.Folder;
        context.ShouldNotBeNull();
        context.Id.ShouldBe(folder.Id.Value);
        context.Name.ShouldBe("Project");
        context.ParentId.ShouldBe(parent.Id.Value);
        context.ParentName.ShouldBe("Documents");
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
        fileEntry.Type.ShouldBe("Personal");
        fileEntry.ContentType.ShouldBe("text/plain");
        fileEntry.Size.ShouldBe(3);
        nextResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var nextContents = await ReadContentsAsync(nextResponse, ct);
        var nextPage = nextContents.Contents;
        nextPage.HasPreviousPage.ShouldBeTrue();
        nextPage.HasNextPage.ShouldBeFalse();
        var nextFileEntry = nextPage.Items.ShouldHaveSingleItem();
        nextFileEntry.Id.ShouldBe(otherFile.Id.Value);
        nextFileEntry.IsFolder.ShouldBeFalse();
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
            var context = contents.Folder;
            context.ShouldNotBeNull();
            context.Id.ShouldBe(folder.Id.Value);
            context.ParentId.ShouldBeNull();
            context.ParentName.ShouldBeNull();
            contents.Contents.TotalCount.ShouldBe(0);
            contents.Contents.Items.ShouldBeEmpty();
        }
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

    private static Folder CreateFolder(FileType type, Guid ownerId)
    {
        return Folder.Create(
            name: FolderName.Create("Documents").Value,
            allowedFileType: type,
            userId: type == FileType.Personal ? UserId.Create(ownerId).Value : null).Value;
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

    private async Task<HttpResponseMessage> SendAsync(Guid id, Guid? userId, string permission, string query = "")
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/folders/{id}/contents{query}");
        if (userId is { } caller)
        {
            request.Headers.Add(TestAuthenticationHandler.UserIdHeader, caller.ToString());
        }

        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permission);
        return await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
