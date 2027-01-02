using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.Application.Messaging.Mediator;
using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Constants;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Deferred.ReconcileVersions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Recurring.ReconcileUploads;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDownloadUrl;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateContentUploadUrl;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Files.Write.CreateContentUploadUrl;

[Collection(ManualReconciliationTestCollectionDefinition.Name)]
public sealed class CreateFileContentUploadUrlEndpointTests(ManualReconciliationTestFixture fixture)
    : FunctionalTestBase(fixture)
{
    private const string Route = "/api/v1/files";

    [Theory(DisplayName = "Content URL should preserve active content when replacement is awaiting confirmation")]
    [InlineData("Personal", true, "file-manager.personal-files.update.own", false)]
    [InlineData("Personal", false, "file-manager.personal-files.update.all", true)]
    [InlineData("Avatar", true, "file-manager.avatars.update", false)]
    public async Task HandleAsync_Should_PreserveActiveContent_When_ReplacementIsAwaitingConfirmation(
        string type, bool own, string permission, bool useWorker)
    {
        var ct = TestContext.Current.CancellationToken;
        var actorId = Guid.NewGuid();
        var file = await SaveAsync(type: type, ownerId: own ? actorId : Guid.NewGuid(), condition: "ready");
        byte[] replacement = [5, 6, 7, 8, 9];

        using var response = await ReserveAsync(
            id: file.Id.Value, size: replacement.Length, actorId: actorId, permission: permission);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var upload = await response.Content.ReadFromJsonAsync<CreateFileContentUploadUrlResponse>(ct);
        upload.ShouldNotBeNull();
        upload.Id.ShouldBe(file.Id.Value);
        upload.ExpiresAt.ShouldBeGreaterThan(DateTimeOffset.UtcNow);
        var pending = await ReadAsync(file.Id.Value);
        pending.Status.ShouldBe(FileStatus.Updating);
        pending.OperationAttemptId.ShouldNotBeNull();
        upload.RequiredHeaders["x-amz-meta-operation-attempt-id"]
            .ShouldBe(pending.OperationAttemptId.Value.ToString());
        pending.VersionId.ShouldBe(file.VersionId);
        pending.Size.ShouldBe(file.Size);
        await AssertDownloadAsync(id: file.Id.Value, actorId: actorId, type: type, expected: [1, 2, 3, 4]);
        using var repeated = await ReserveAsync(
            id: file.Id.Value, size: replacement.Length, actorId: actorId, permission: permission);
        repeated.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var premature = await CompleteAsync(id: file.Id.Value, actorId: actorId, permission: permission);
        premature.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        if (useWorker)
        {
            await AgeAsync(file.Id.Value, expired: false);
            await ReconcileAsync();
            (await ReadAsync(file.Id.Value)).Status.ShouldBe(FileStatus.Updating);
        }

        await UploadAsync(upload, replacement);
        await AssertDownloadAsync(id: file.Id.Value, actorId: actorId, type: type, expected: [1, 2, 3, 4]);
        if (useWorker)
        {
            await ReconcileAsync();
        }
        else
        {
            using var completed = await CompleteAsync(id: file.Id.Value, actorId: actorId, permission: permission);
            completed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            using var retry = await CompleteAsync(id: file.Id.Value, actorId: actorId, permission: permission);
            retry.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        var stored = await ReadAsync(file.Id.Value);
        stored.Status.ShouldBe(FileStatus.Ready);
        stored.OperationAttemptId.ShouldBeNull();
        stored.StorageKey.ShouldBe(file.StorageKey);
        stored.Name.ShouldBe(file.Name);
        stored.Type.ShouldBe(file.Type);
        stored.UserId.ShouldBe(file.UserId);
        stored.FolderId.ShouldBe(file.FolderId);
        stored.VersionId.ShouldNotBe(file.VersionId);
        stored.ContentType!.Value.ShouldBe("application/octet-stream");
        stored.Size!.Value.ShouldBe(replacement.Length);
        await AssertDownloadAsync(id: file.Id.Value, actorId: actorId, type: type, expected: replacement);
        await using var scope = Fixture.CreateScope();
        var metadata = await scope.ServiceProvider.GetRequiredService<IFileStorage>().GetMetadataAsync(
            key: stored.StorageKey.Value, versionId: stored.VersionId!.Value, cancellationToken: ct);
        metadata.ShouldNotBeNull();
        metadata.Metadata[FileMetadataNames.OperationAttemptId].ShouldBe(pending.OperationAttemptId.Value.ToString());
    }

    [Theory(DisplayName = "Content URL should retain the accepted version when an earlier attempt finishes late")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_RetainAcceptedVersion_When_AnEarlierAttemptFinishesLate(bool useWorker)
    {
        var ct = TestContext.Current.CancellationToken;
        var actorId = Guid.NewGuid();
        const string Permission = "file-manager.personal-files.update.own";
        var file = await SaveAsync(type: "Personal", ownerId: actorId, condition: "ready");
        using var firstResponse = await ReserveAsync(
            id: file.Id.Value, size: 3, actorId: actorId, permission: Permission);
        firstResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var first = await firstResponse.Content.ReadFromJsonAsync<CreateFileContentUploadUrlResponse>(ct);
        first.ShouldNotBeNull();
        await AgeAsync(file.Id.Value, expired: true);
        await ReconcileAsync();
        var cancelled = await ReadAsync(file.Id.Value);
        cancelled.Status.ShouldBe(FileStatus.Ready);
        cancelled.VersionId.ShouldBe(file.VersionId);
        cancelled.OperationAttemptId.ShouldBeNull();
        using var secondResponse = await ReserveAsync(
            id: file.Id.Value, size: 2, actorId: actorId, permission: Permission);
        secondResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var second = await secondResponse.Content.ReadFromJsonAsync<CreateFileContentUploadUrlResponse>(ct);
        second.ShouldNotBeNull();
        await UploadAsync(second, [5, 6]);
        await using var scope = Fixture.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var key = file.StorageKey.Value;
        var newer = await storage.GetMetadataAsync(key, ct);
        newer.ShouldNotBeNull();
        var attemptId = Guid.Parse(first.RequiredHeaders["x-amz-meta-operation-attempt-id"]);
        var check = new ReconcileFileVersionsCommand(file.Id.Value, key, attemptId);
        await UploadAsync(first, [9, 9, 9]);
        var replay = await storage.GetMetadataAsync(key, ct);
        replay.ShouldNotBeNull();
        replay.VersionId.ShouldNotBe(newer.VersionId);
        (await mediator.SendAsync(check, ct)).IsSuccess.ShouldBeTrue();
        (await storage.GetMetadataAsync(key, ct))!.VersionId.ShouldBe(replay.VersionId);

        if (useWorker)
        {
            await AgeAsync(file.Id.Value, expired: false);
            await ReconcileAsync();
        }
        else
        {
            using var completed = await CompleteAsync(id: file.Id.Value, actorId: actorId, permission: Permission);
            completed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var retry = await CompleteAsync(id: file.Id.Value, actorId: actorId, permission: Permission);

        retry.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var accepted = await ReadAsync(file.Id.Value);
        accepted.Status.ShouldBe(FileStatus.Ready);
        accepted.Size!.Value.ShouldBe(2);
        await AssertDownloadAsync(id: file.Id.Value, actorId: actorId, type: "Personal", expected: [5, 6]);
        await UploadAsync(first, [7, 7, 7]);
        using var repeated = await CompleteAsync(id: file.Id.Value, actorId: actorId, permission: Permission);
        repeated.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ReadAsync(file.Id.Value)).VersionId.ShouldBe(accepted.VersionId);
        accepted.VersionId!.Value.ShouldBe(newer.VersionId);
        (await mediator.SendAsync(check, ct)).IsSuccess.ShouldBeTrue();
        (await storage.GetMetadataAsync(key, ct))!.VersionId.ShouldBe(newer.VersionId);
        await AssertDownloadAsync(id: file.Id.Value, actorId: actorId, type: "Personal", expected: [5, 6]);
    }

    [Theory(DisplayName = "Content upload URL should reject the request when update access is unavailable")]
    [InlineData("Personal", false, "file-manager.personal-files.update.own", HttpStatusCode.NotFound)]
    [InlineData("Personal", true, "file-manager.personal-files.create.own", HttpStatusCode.NotFound)]
    [InlineData("Personal", true, "file-manager.personal-files.read.all", HttpStatusCode.NotFound)]
    [InlineData("Avatar", true, "file-manager.avatars.create", HttpStatusCode.NotFound)]
    [InlineData("Personal", true, "anonymous", HttpStatusCode.Unauthorized)]
    public async Task HandleAsync_Should_RejectRequest_When_UpdateAccessIsUnavailable(
        string type, bool own, string permission, HttpStatusCode expected)
    {
        var actorId = Guid.NewGuid();
        var file = await SaveAsync(type: type, ownerId: own ? actorId : Guid.NewGuid(), condition: "ready");

        using var response = await ReserveAsync(
            id: file.Id.Value, size: 7, actorId: permission == "anonymous" ? null : actorId, permission: permission);

        response.StatusCode.ShouldBe(expected);
        var stored = await ReadAsync(file.Id.Value);
        stored.Status.ShouldBe(FileStatus.Ready);
        stored.VersionId.ShouldBe(file.VersionId);
        stored.OperationAttemptId.ShouldBeNull();
    }

    [Theory(DisplayName = "Content upload URL should preserve the file when the request cannot start")]
    [InlineData("pending", HttpStatusCode.Conflict)]
    [InlineData("updating", HttpStatusCode.Conflict)]
    [InlineData("deleting", HttpStatusCode.Conflict)]
    [InlineData("relocating", HttpStatusCode.Conflict)]
    [InlineData("deleted", HttpStatusCode.NotFound)]
    [InlineData("missing", HttpStatusCode.NotFound)]
    [InlineData("id", HttpStatusCode.BadRequest)]
    [InlineData("size", HttpStatusCode.BadRequest)]
    [InlineData("content-type", HttpStatusCode.BadRequest)]
    public async Task HandleAsync_Should_PreserveFile_When_TheRequestCannotStart(
        string condition, HttpStatusCode expected)
    {
        var actorId = Guid.NewGuid();
        var file = await SaveAsync(type: "Personal", ownerId: actorId, condition: condition);

        using var response = await ReserveAsync(
            id: condition == "id" ? Guid.Empty : condition == "missing" ? Guid.NewGuid() : file.Id.Value,
            size: condition == "size" ? 0 : 7,
            actorId: actorId,
            permission: "file-manager.personal-files.update.all",
            contentType: condition == "content-type" ? "text/*" : "application/octet-stream");

        response.StatusCode.ShouldBe(expected);
        var stored = await ReadAsync(file.Id.Value);
        stored.Status.ShouldBe(file.Status);
        stored.VersionId.ShouldBe(file.VersionId);
        stored.OperationAttemptId.ShouldBe(file.OperationAttemptId);
    }

    private static async Task UploadAsync(CreateFileContentUploadUrlResponse upload, byte[] bytes)
    {
        using var client = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Put, upload.Url)
        {
            Content = new ByteArrayContent(bytes)
        };
        foreach (var header in upload.RequiredHeaders)
        {
            if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value))
            {
                request.Content.Headers.TryAddWithoutValidation(header.Key, header.Value).ShouldBeTrue();
            }
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task<HttpResponseMessage> ReserveAsync(
        Guid id,
        long size,
        Guid? actorId,
        string permission,
        string contentType = "application/octet-stream")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Route}/{id}/content/upload-url");
        if (actorId is { } userId)
        {
            request.Headers.Add(TestAuthenticationHandler.UserIdHeader, userId.ToString());
        }
        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permission);
        request.Content = JsonContent.Create(new CreateFileContentUploadUrlRequest(contentType, size));

        return await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private async Task<HttpResponseMessage> CompleteAsync(Guid id, Guid actorId, string permission)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Route}/{id}/complete-upload");
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, actorId.ToString());
        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permission);

        return await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private async Task AssertDownloadAsync(Guid id, Guid actorId, string type, byte[] expected)
    {
        var ct = TestContext.Current.CancellationToken;
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Route}/{id}/download-url");
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, actorId.ToString());
        request.Headers.Add(
            TestAuthenticationHandler.PermissionsHeader,
            type == "Personal" ? "file-manager.personal-files.read.all" : "file-manager.avatars.read");
        using var response = await Fixture.Client.SendAsync(request, ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var download = await response.Content.ReadFromJsonAsync<GetFileDownloadUrlResponse>(ct);
        download.ShouldNotBeNull();
        using var client = new HttpClient();
        using var downloaded = await client.GetAsync(download.Url, ct);
        downloaded.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await downloaded.Content.ReadAsByteArrayAsync(ct)).ShouldBe(expected);
    }

    private async Task<File> SaveAsync(string type, Guid ownerId, string condition)
    {
        var ct = TestContext.Current.CancellationToken;
        var file = File.Create(
            name: FileName.Create("original.txt").Value,
            type: FileType.FromName(type),
            userId: type == "Personal" ? UserId.Create(ownerId).Value : null).Value;
        await using var scope = Fixture.CreateScope();
        await using var content = new MemoryStream([1, 2, 3, 4]);
        var uploaded = await scope.ServiceProvider.GetRequiredService<IFileStorage>().UploadAsync(
            key: file.StorageKey.Value,
            content: content,
            contentType: "text/plain",
            metadata: System.Collections.ObjectModel.ReadOnlyDictionary<string, string>.Empty,
            cancellationToken: ct);
        if (condition != "pending")
        {
            file.CompleteUpload(
                contentType: FileContentType.Create("text/plain").Value,
                size: FileSize.Create(4).Value,
                versionId: FileVersionId.Create(uploaded.VersionId).Value);
        }
        if (condition == "updating")
        {
            file.BeginContentUpdate();
        }
        if (condition == "deleting")
        {
            file.BeginDeletion();
        }
        if (condition == "relocating")
        {
            file.Update(name: file.Name, type: file.Type, userId: UserId.Create(Guid.NewGuid()).Value, folder: null);
        }
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.Add(file);
        await db.SaveChangesAsync(ct);
        if (condition == "deleted")
        {
            db.Remove(file);
            await db.SaveChangesAsync(ct);
        }

        return file;
    }

    private async Task<File> ReadAsync(Guid id)
    {
        await using var scope = Fixture.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>()
            .Set<File>()
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(file => file.Id == FileId.Create(id).Value, TestContext.Current.CancellationToken);
    }

    private async Task AgeAsync(Guid id, bool expired)
    {
        await using var scope = Fixture.CreateScope();
        var timestamp = expired ? DateTime.UtcNow.AddDays(-2) : DateTime.UtcNow.AddMinutes(-20);
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE file_manager.files SET updated_at = {timestamp} WHERE id = {id}",
            TestContext.Current.CancellationToken);
    }

    private async Task ReconcileAsync()
    {
        await using var scope = Fixture.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IMediator>().SendAsync(
            new ReconcileFileUploadsCommand(), TestContext.Current.CancellationToken);
        result.IsSuccess.ShouldBeTrue();
    }
}
