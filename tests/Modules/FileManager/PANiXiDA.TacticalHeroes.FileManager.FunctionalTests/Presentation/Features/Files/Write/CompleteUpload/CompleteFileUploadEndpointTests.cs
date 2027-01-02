using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.Application.Messaging.Mediator;
using PANiXiDA.Core.Application.Storage;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Deferred.ReconcileVersions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDownloadUrl;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateUploadUrl;

using static PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations.FileTypeExtensions;

using AppFileStatus = PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations.FileStatus;
using AppFileType = PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations.FileType;
using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Files.Write.CompleteUpload;

[Collection(ManualReconciliationTestCollectionDefinition.Name)]
public sealed class CompleteFileUploadEndpointTests(ManualReconciliationTestFixture fixture)
    : FunctionalTestBase(fixture)
{
    private const string Route = "/api/v1/files";

    [Theory(DisplayName = "Complete upload endpoint should allow immediate download when presigned upload succeeds")]
    [InlineData(AppFileType.Personal, true, false, "file-manager.personal-files.create.own")]
    [InlineData(AppFileType.Personal, false, true, "file-manager.personal-files.create.all")]
    [InlineData(AppFileType.Avatar, false, false, "file-manager.avatars.create")]
    public async Task HandleAsync_Should_AllowImmediateDownload_When_PresignedUploadSucceeds(
        AppFileType type, bool personalRoute, bool foreignOwner, string permission)
    {
        var ct = TestContext.Current.CancellationToken;
        var actorId = Guid.NewGuid();
        Guid? ownerId = type == AppFileType.Personal ? foreignOwner ? Guid.NewGuid() : actorId : null;
        var upload = await ReserveAsync(type, personalRoute, actorId, ownerId, permission);
        using var premature = await SendAsync(upload.Id, actorId, permission);
        premature.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadAsync(upload.Id)).Status.ShouldBe(AppFileStatus.PendingUpload);
        using var client = new HttpClient();
        await PutAsync(client, upload, [1, 2, 3, 4]);
        (await ReadAsync(upload.Id)).Status.ShouldBe(AppFileStatus.PendingUpload);

        using var completed = await SendAsync(upload.Id, actorId, permission);

        completed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await completed.Content.ReadAsByteArrayAsync(ct)).ShouldBeEmpty();
        var stored = await ReadAsync(upload.Id);
        stored.Status.ShouldBe(AppFileStatus.Ready);
        stored.ContentType.ShouldBe("text/plain");
        stored.Size.ShouldBe(4);
        stored.UserId.ShouldBe(ownerId);
        stored.Type.ShouldBe(type);
        stored.DeletedAt.ShouldBeNull();
        var version = await VersionAsync(upload.Id);
        using var repeated = await SendAsync(upload.Id, actorId, permission);
        repeated.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await VersionAsync(upload.Id)).ShouldBe(version);
        var readPermission = type == AppFileType.Avatar ? "file-manager.avatars.read" : foreignOwner
            ? "file-manager.personal-files.read.all" : "file-manager.personal-files.read.own";
        await AssertDownloadUrlAsync(client, upload.Id, actorId, readPermission, [1, 2, 3, 4]);
    }

    [Theory(DisplayName = "Confirmed content should stay unchanged when the upload link is reused")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HandleAsync_Should_KeepConfirmedContent_When_TheUploadLinkIsReused(bool personalRoute)
    {
        var ct = TestContext.Current.CancellationToken;
        var actorId = Guid.NewGuid();
        const string CreatePermission = "file-manager.personal-files.create.own";
        const string ReadPermission = "file-manager.personal-files.read.own";
        byte[] original = [1, 2, 3, 4];
        var upload = await ReserveAsync(
            type: AppFileType.Personal,
            personalRoute: personalRoute,
            actorId: actorId,
            ownerId: actorId,
            permission: CreatePermission);
        using var client = new HttpClient();
        await PutAsync(client, upload, original);
        using var completed = await SendAsync(upload.Id, actorId, CreatePermission);
        completed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var accepted = await ReadAsync(upload.Id);
        accepted.Status.ShouldBe(AppFileStatus.Ready);
        accepted.VersionId.ShouldNotBeNullOrEmpty();

        await PutAsync(client, upload, [5, 6, 7, 8]);

        await using var scope = Fixture.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
        var latest = await storage.GetMetadataAsync(accepted.StorageKey, ct);
        latest.ShouldNotBeNull();
        latest.VersionId.ShouldNotBeNullOrEmpty();
        latest.VersionId.ShouldNotBe(accepted.VersionId);
        accepted.Size.ShouldBe(latest.Size);
        accepted.ContentType.ShouldBe(latest.ContentType);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Route}/{upload.Id}/download");
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, actorId.ToString());
        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, ReadPermission);
        using var direct = await Fixture.Client.SendAsync(request, ct);
        direct.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await direct.Content.ReadAsByteArrayAsync(ct)).ShouldBe(original);
        await AssertDownloadUrlAsync(client, upload.Id, actorId, ReadPermission, original);
        using var repeated = await SendAsync(upload.Id, actorId, CreatePermission);
        repeated.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAsync(upload.Id)).VersionId.ShouldBe(accepted.VersionId);

        var attemptId = Guid.Parse(upload.RequiredHeaders["x-amz-meta-operation-attempt-id"]);
        var check = new ReconcileFileVersionsCommand(upload.Id, accepted.StorageKey, attemptId);
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        (await mediator.SendAsync(check, ct)).IsSuccess.ShouldBeTrue();
        (await mediator.SendAsync(check, ct)).IsSuccess.ShouldBeTrue();
        (await storage.GetMetadataAsync(accepted.StorageKey, ct))!.VersionId.ShouldBe(accepted.VersionId);
        (await storage.GetMetadataAsync(accepted.StorageKey, latest.VersionId, ct)).ShouldBeNull();
        await AssertDownloadUrlAsync(client, upload.Id, actorId, ReadPermission, original);
    }

    [Theory(DisplayName = "Complete upload endpoint should conceal the file when creation scope is denied")]
    [InlineData(AppFileType.Personal, true, "file-manager.personal-files.create.own")]
    [InlineData(AppFileType.Personal, false, "file-manager.personal-files.read.own")]
    [InlineData(AppFileType.Personal, false, "file-manager.personal-files.update.all")]
    [InlineData(AppFileType.Personal, false, "")]
    [InlineData(AppFileType.Avatar, false, "file-manager.personal-files.create.all")]
    [InlineData(AppFileType.Avatar, false, "file-manager.avatars.read")]
    public async Task HandleAsync_Should_ConcealFile_When_CreationScopeIsDenied(
        AppFileType type, bool foreignOwner, string permission)
    {
        var actorId = Guid.NewGuid();
        Guid? ownerId = type == AppFileType.Personal ? foreignOwner ? Guid.NewGuid() : actorId : null;
        var file = await AddFileAsync(type, ownerId);
        await UploadAsync(file, [1, 2, 3, 4]);
        var version = await VersionAsync(file.Id.Value);

        using var response = await SendAsync(file.Id.Value, actorId, permission);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadAsync(file.Id.Value)).Status.ShouldBe(AppFileStatus.PendingUpload);
        (await VersionAsync(file.Id.Value)).ShouldBe(version);
    }

    [Theory(DisplayName = "Complete upload endpoint should reject lookup when identifier or file is unavailable")]
    [InlineData("empty", HttpStatusCode.BadRequest)]
    [InlineData("missing", HttpStatusCode.NotFound)]
    [InlineData("deleted", HttpStatusCode.NotFound)]
    public async Task HandleAsync_Should_RejectLookup_When_IdentifierOrFileIsUnavailable(
        string scenario, HttpStatusCode expected)
    {
        var actorId = Guid.NewGuid();
        var id = scenario == "empty" ? Guid.Empty : Guid.NewGuid();
        if (scenario == "deleted")
        {
            var file = await AddFileAsync(AppFileType.Personal, actorId, deleted: true);
            id = file.Id.Value;
        }

        using var response = await SendAsync(id, actorId, "file-manager.personal-files.create.own");

        response.StatusCode.ShouldBe(expected);
    }

    [Theory(DisplayName = "Complete upload endpoint should preserve pending files when stored content is unusable")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_PreservePendingFiles_When_StoredContentIsUnusable(bool emptyObject)
    {
        var actorId = Guid.NewGuid();
        var file = await AddFileAsync(AppFileType.Personal, actorId);
        if (emptyObject)
        {
            await UploadAsync(file, []);
        }
        var version = await VersionAsync(file.Id.Value);

        using var response = await SendAsync(file.Id.Value, actorId, "file-manager.personal-files.create.own");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var stored = await ReadAsync(file.Id.Value);
        stored.Status.ShouldBe(AppFileStatus.PendingUpload);
        stored.ContentType.ShouldBeNull();
        stored.Size.ShouldBeNull();
        stored.DeletedAt.ShouldBeNull();
        (await VersionAsync(file.Id.Value)).ShouldBe(version);
    }

    [Fact(DisplayName = "Complete upload endpoint should preserve deletion intent when file is being deleted")]
    public async Task HandleAsync_Should_PreserveDeletionIntent_When_FileIsBeingDeleted()
    {
        var actorId = Guid.NewGuid();
        var file = await AddFileAsync(AppFileType.Personal, actorId, deleting: true);
        await UploadAsync(file, [1, 2, 3, 4]);
        var version = await VersionAsync(file.Id.Value);

        using var response = await SendAsync(file.Id.Value, actorId, "file-manager.personal-files.create.own");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var stored = await ReadAsync(file.Id.Value);
        stored.Status.ShouldBe(AppFileStatus.Deleting);
        stored.DeletedAt.ShouldBeNull();
        (await VersionAsync(file.Id.Value)).ShouldBe(version);
    }

    [Fact(DisplayName = "Complete upload endpoint should require authentication when caller is anonymous")]
    public async Task HandleAsync_Should_RequireAuthentication_When_CallerIsAnonymous()
    {
        var actorId = Guid.NewGuid();
        var file = await AddFileAsync(AppFileType.Personal, actorId);

        using var response = await SendAsync(file.Id.Value, actorId: null, permission: "");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ReadAsync(file.Id.Value)).Status.ShouldBe(AppFileStatus.PendingUpload);
    }

    private static async Task PutAsync(HttpClient client, CreateFileUploadUrlResponse upload, byte[] bytes)
    {
        using var put = new HttpRequestMessage(HttpMethod.Put, upload.Url);
        put.Content = new ByteArrayContent(bytes);
        foreach (var header in upload.RequiredHeaders)
        {
            put.Content.Headers.TryAddWithoutValidation(header.Key, header.Value).ShouldBeTrue();
        }
        using var uploaded = await client.SendAsync(put, TestContext.Current.CancellationToken);
        uploaded.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task<CreateFileUploadUrlResponse> ReserveAsync(
        AppFileType type, bool personalRoute, Guid actorId, Guid? ownerId, string permission)
    {
        var ct = TestContext.Current.CancellationToken;
        var createRoute = personalRoute ? $"{Route}/personal/upload-url" : $"{Route}/upload-url";
        using var reserve = new HttpRequestMessage(HttpMethod.Post, createRoute);
        reserve.Headers.Add(TestAuthenticationHandler.UserIdHeader, actorId.ToString());
        reserve.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permission);
        reserve.Content = JsonContent.Create(
            new CreateFileUploadUrlRequest("file.txt", type.ToString(), "text/plain", 4, ownerId));
        using var reserved = await Fixture.Client.SendAsync(reserve, ct);
        reserved.StatusCode.ShouldBe(HttpStatusCode.Created);
        var upload = await reserved.Content.ReadFromJsonAsync<CreateFileUploadUrlResponse>(ct);
        upload.ShouldNotBeNull();
        return upload;
    }

    private async Task AssertDownloadUrlAsync(
        HttpClient client, Guid id, Guid actorId, string permission, byte[] expected)
    {
        var ct = TestContext.Current.CancellationToken;
        using var downloadRequest = new HttpRequestMessage(HttpMethod.Get, $"{Route}/{id}/download-url");
        downloadRequest.Headers.Add(TestAuthenticationHandler.UserIdHeader, actorId.ToString());
        downloadRequest.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permission);
        using var downloadResponse = await Fixture.Client.SendAsync(downloadRequest, ct);
        downloadResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var download = await downloadResponse.Content.ReadFromJsonAsync<GetFileDownloadUrlResponse>(ct);
        download.ShouldNotBeNull();
        using var downloaded = await client.GetAsync(download.Url, ct);
        downloaded.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await downloaded.Content.ReadAsByteArrayAsync(ct)).ShouldBe(expected);
    }

    private async Task<HttpResponseMessage> SendAsync(Guid id, Guid? actorId, string permission)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, $"{Route}/{id}/complete-upload");
        if (actorId is { } userId)
        {
            message.Headers.Add(TestAuthenticationHandler.UserIdHeader, userId.ToString());
        }
        message.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permission);
        return await Fixture.Client.SendAsync(message, TestContext.Current.CancellationToken);
    }

    private async Task<File> AddFileAsync(AppFileType type, Guid? ownerId, bool deleted = false, bool deleting = false)
    {
        var file = File.Create(
            FileName.Create("file.txt").Value, type.ToDomain(), UserId.Create(ownerId).Value).Value;
        if (deleting)
        {
            file.BeginDeletion();
        }
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.Add(file);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        if (deleted)
        {
            db.Remove(file);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        return file;
    }

    private async Task UploadAsync(File file, byte[] bytes)
    {
        await using var scope = Fixture.CreateScope();
        await using var content = new MemoryStream(bytes);
        await scope.ServiceProvider.GetRequiredService<IFileStorage>()
            .UploadAsync(file.StorageKey.Value, content, "text/plain", TestContext.Current.CancellationToken);
    }

    private async Task<FileReadDbModel> ReadAsync(Guid id)
    {
        await using var scope = Fixture.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>()
            .Set<FileReadDbModel>()
            .IgnoreQueryFilters()
            .SingleAsync(file => file.Id == id, TestContext.Current.CancellationToken);
    }

    private async Task<uint> VersionAsync(Guid id)
    {
        await using var scope = Fixture.CreateScope();
        var fileId = FileId.Create(id).Value;
        return await scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>()
            .Set<File>()
            .Where(file => file.Id == fileId)
            .Select(file => EF.Property<uint>(file, "xmin"))
            .SingleAsync(TestContext.Current.CancellationToken);
    }
}
