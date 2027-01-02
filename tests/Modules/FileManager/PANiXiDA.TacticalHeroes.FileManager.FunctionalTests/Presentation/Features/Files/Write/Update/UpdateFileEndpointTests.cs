using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.Application.Messaging.Mediator;
using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Constants;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Recurring.ReconcileUploads;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Recurring.ReconcileDeletions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDownloadUrl;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.Update;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Write.Update;

using static PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations.FileStatusExtensions;
using static PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations.FileTypeExtensions;

using AppFileStatus = PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations.FileStatus;
using AppFileType = PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations.FileType;
using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Files.Write.Update;

[Collection(ManualReconciliationTestCollectionDefinition.Name)]
public sealed class UpdateFileEndpointTests(ManualReconciliationTestFixture fixture) : FunctionalTestBase(fixture)
{
    private const string Route = "/api/v1/files";
    private const string AllUpdates = "file-manager.personal-files.update.all,file-manager.avatars.update";

    [Theory(DisplayName = "PUT file should preserve downloadable content when type and owner change")]
    [InlineData(AppFileType.Personal, AppFileType.Personal)]
    [InlineData(AppFileType.Personal, AppFileType.Avatar)]
    [InlineData(AppFileType.Avatar, AppFileType.Personal)]
    [InlineData(AppFileType.Avatar, AppFileType.Avatar)]
    public async Task HandleAsync_Should_PreserveDownloadableContent_When_TypeAndOwnerChange(
        AppFileType sourceType,
        AppFileType targetType)
    {
        var ct = TestContext.Current.CancellationToken;
        var actorId = Guid.NewGuid();
        var ownerId = targetType == AppFileType.Personal ? Guid.NewGuid() : (Guid?)null;
        var file = CreateFile(sourceType, actorId);
        var folder = CreateFolder(targetType, ownerId);
        byte[] bytes = [1, 2, 3, 4];
        await using (var scope = Fixture.CreateScope())
        {
            await using var content = new MemoryStream(bytes);
            var uploaded = await scope.ServiceProvider.GetRequiredService<IFileStorage>().UploadAsync(
                file.StorageKey.Value,
                content,
                "text/plain",
                System.Collections.ObjectModel.ReadOnlyDictionary<string, string>.Empty,
                ct);
            file.CompleteUpload(
                FileContentType.Create("text/plain").Value,
                FileSize.Create(bytes.Length).Value,
                FileVersionId.Create(uploaded.VersionId).Value);
        }
        await SaveAsync(file, folder);
        var body = new UpdateFileRequest("after.txt", targetType.ToString(), ownerId, folder.Id.Value);

        using var response = await SendAsync(file.Id.Value, body, actorId, AllUpdates);
        using var retry = await SendAsync(file.Id.Value, body, actorId, AllUpdates);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        retry.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await response.Content.ReadAsByteArrayAsync(ct)).ShouldBeEmpty();
        var stored = await ReadAsync(file.Id.Value);
        stored.Name.ShouldBe("after.txt");
        stored.Type.ShouldBe(targetType);
        stored.UserId.ShouldBe(ownerId);
        stored.FolderId.ShouldBe(folder.Id.Value);
        stored.StorageKey.ShouldBe(targetType == AppFileType.Personal
            ? $"personal/{ownerId}/{file.Id.Value}"
            : $"avatar/{file.Id.Value}");
        stored.Status.ShouldBe(AppFileStatus.Ready);
        stored.ContentType.ShouldBe("text/plain");
        stored.Size.ShouldBe(bytes.Length);
        stored.VersionId.ShouldNotBeNullOrWhiteSpace();
        if (stored.StorageKey != file.StorageKey.Value)
        {
            stored.VersionId.ShouldNotBe(file.VersionId!.Value);
        }
        stored.OperationAttemptId.ShouldBeNull();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Route}/{file.Id.Value}/download-url");
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, (ownerId ?? actorId).ToString());
        request.Headers.Add(
            TestAuthenticationHandler.PermissionsHeader,
            targetType == AppFileType.Personal ? "file-manager.personal-files.read.own" : "file-manager.avatars.read");
        using var downloadResponse = await Fixture.Client.SendAsync(request, ct);
        downloadResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var download = await downloadResponse.Content.ReadFromJsonAsync<GetFileDownloadUrlResponse>(ct);
        download.ShouldNotBeNull();
        using var client = new HttpClient();
        using var downloaded = await client.GetAsync(download.Url, ct);
        downloaded.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await downloaded.Content.ReadAsByteArrayAsync(ct)).ShouldBe(bytes);
        downloaded.Content.Headers.ContentDisposition!.FileNameStar.ShouldBe("after.txt");
        if (sourceType == AppFileType.Personal && targetType == AppFileType.Personal)
        {
            using var previousOwnerRequest = new HttpRequestMessage(
                HttpMethod.Get,
                $"{Route}/{file.Id.Value}/download-url");
            previousOwnerRequest.Headers.Add(TestAuthenticationHandler.UserIdHeader, actorId.ToString());
            previousOwnerRequest.Headers
                .Add(TestAuthenticationHandler.PermissionsHeader, "file-manager.personal-files.read.own");
            using var denied = await Fixture.Client.SendAsync(previousOwnerRequest, ct);
            denied.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }
    }

    [Theory(DisplayName = "PUT file should apply update scopes when type and ownership vary")]
    [InlineData(AppFileType.Personal, true, "file-manager.personal-files.update.own", 204)]
    [InlineData(AppFileType.Personal, false, "file-manager.personal-files.update.own", 404)]
    [InlineData(AppFileType.Personal, false, "file-manager.personal-files.update.all", 204)]
    [InlineData(AppFileType.Personal, true, "file-manager.personal-files.read.all", 404)]
    [InlineData(AppFileType.Avatar, false, "file-manager.avatars.update", 204)]
    [InlineData(AppFileType.Avatar, false, "file-manager.personal-files.update.all", 404)]
    public async Task HandleAsync_Should_ApplyUpdateScopes_When_TypeAndOwnershipVary(
        AppFileType type,
        bool own,
        string permission,
        int code)
    {
        var actorId = Guid.NewGuid();
        var file = CreateFile(type, own ? actorId : Guid.NewGuid());
        await SaveAsync(file);

        using var response = await SendAsync(
            file.Id.Value,
            new UpdateFileRequest("after.txt", type.ToString(), file.UserId?.Value),
            actorId,
            permission);

        ((int)response.StatusCode).ShouldBe(code);
        (await ReadAsync(file.Id.Value)).Name.ShouldBe(code == 204 ? "after.txt" : "before.txt");
    }

    [Theory(DisplayName = "PUT file should deny the transition when new scope is forbidden")]
    [InlineData(AppFileType.Personal, AppFileType.Personal, "file-manager.personal-files.update.own")]
    [InlineData(AppFileType.Personal, AppFileType.Avatar, "file-manager.personal-files.update.all")]
    [InlineData(AppFileType.Avatar, AppFileType.Personal, "file-manager.avatars.update")]
    public async Task HandleAsync_Should_DenyTransition_When_NewScopeIsForbidden(
        AppFileType sourceType,
        AppFileType targetType,
        string permission)
    {
        var actorId = Guid.NewGuid();
        var file = CreateFile(sourceType, actorId);
        await SaveAsync(file);

        using var response = await SendAsync(
            file.Id.Value,
            new UpdateFileRequest(
                "after.txt", targetType.ToString(), targetType == AppFileType.Personal ? Guid.NewGuid() : null),
            actorId,
            permission);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var stored = await ReadAsync(file.Id.Value);
        stored.Name.ShouldBe("before.txt");
        stored.Type.ShouldBe(sourceType);
        stored.UserId.ShouldBe(file.UserId?.Value);
    }

    [Theory(DisplayName = "PUT file should preserve all fields when request is invalid or unavailable")]
    [InlineData("id", 400)]
    [InlineData("name", 400)]
    [InlineData("type", 400)]
    [InlineData("owner", 400)]
    [InlineData("folder", 400)]
    [InlineData("missing-owner", 400)]
    [InlineData("unexpected-owner", 400)]
    [InlineData("missing", 404)]
    [InlineData("deleted", 404)]
    [InlineData("deleting", 409)]
    [InlineData("updating", 409)]
    [InlineData("folder-missing", 404)]
    [InlineData("folder-type", 400)]
    [InlineData("folder-owner", 400)]
    [InlineData("folder-forbidden", 404)]
    [InlineData("anonymous", 401)]
    public async Task HandleAsync_Should_PreserveAllFields_When_RequestIsInvalidOrUnavailable(string kind, int code)
    {
        var actorId = Guid.NewGuid();
        var file = CreateFile(AppFileType.Personal, actorId);
        var original = CreateFolder(AppFileType.Personal, actorId);
        var folder = CreateFolder(
            kind == "folder-type" ? AppFileType.Avatar : AppFileType.Personal,
            kind == "folder-type" ? null : kind is "folder-owner" or "folder-forbidden" ? Guid.NewGuid() : actorId);
        file.MoveTo(original);
        if (kind == "deleting")
        {
            file.BeginDeletion();
        }
        if (kind == "updating")
        {
            file.CompleteUpload(
                FileContentType.Create("text/plain").Value,
                FileSize.Create(5).Value,
                FileVersionId.Create("initial").Value);
            file.BeginContentUpdate();
        }
        await SaveAsync(file, original, folder);
        if (kind == "deleted")
        {
            await using var scope = Fixture.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            db.Remove(
                await db.Set<File>().SingleAsync(item => item.Id == file.Id, TestContext.Current.CancellationToken));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        var request = new
        {
            Name = kind == "name" ? "../file.txt" : "after.txt",
            Type = kind == "type" ? "unknown" : kind == "unexpected-owner" ? "Avatar" : "Personal",
            UserId = kind == "owner" ? (Guid?)Guid.Empty : kind == "missing-owner" ? null : actorId,
            FolderId = kind == "folder" ? Guid.Empty : kind == "folder-missing" ? Guid.NewGuid() : folder.Id.Value
        };

        using var response = await SendAsync(
            kind == "missing" ? Guid.NewGuid() : kind == "id" ? Guid.Empty : file.Id.Value,
            request,
            kind == "anonymous" ? null : actorId,
            kind == "folder-forbidden" ? "file-manager.personal-files.update.own" : AllUpdates);

        ((int)response.StatusCode).ShouldBe(code);
        var stored = await ReadAsync(file.Id.Value);
        stored.Name.ShouldBe("before.txt");
        stored.Type.ShouldBe(AppFileType.Personal);
        stored.UserId.ShouldBe(actorId);
        stored.FolderId.ShouldBe(original.Id.Value);
        stored.Status.ShouldBe(file.Status.ToEnum());
        stored.VersionId.ShouldBe(file.VersionId?.Value);
        stored.OperationAttemptId.ShouldBe(file.OperationAttemptId?.Value);
        stored.StorageKey.ShouldBe(file.StorageKey.Value);
    }

    [Theory(DisplayName = "PUT file should clear optional fields when fields are null or omitted")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_ClearOptionalFields_When_FieldsAreNullOrOmitted(bool omitted)
    {
        var actorId = Guid.NewGuid();
        var file = CreateFile(AppFileType.Personal, actorId);
        var folder = CreateFolder(AppFileType.Personal, actorId);
        file.MoveTo(folder);
        await UploadFileAsync(file);
        await SaveAsync(file, folder);
        object body = omitted
            ? new { Name = "after.txt", Type = "Avatar" }
            : new UpdateFileRequest("after.txt", AppFileType.Avatar.ToString());

        using var response = await SendAsync(file.Id.Value, body, actorId, AllUpdates);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var stored = await ReadAsync(file.Id.Value);
        stored.Name.ShouldBe("after.txt");
        stored.Type.ShouldBe(AppFileType.Avatar);
        stored.UserId.ShouldBeNull();
        stored.FolderId.ShouldBeNull();
        stored.StorageKey.ShouldBe($"avatar/{file.Id.Value}");
        stored.Status.ShouldBe(AppFileStatus.Ready);
    }

    [Theory(DisplayName = "PUT file should preserve scope consistency when folder update runs concurrently")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_PreserveScopeConsistency_When_FolderUpdateRunsConcurrently(bool changeType)
    {
        var ct = TestContext.Current.CancellationToken;
        var actorId = Guid.NewGuid();
        var file = CreateFile(AppFileType.Personal, actorId);
        var folder = CreateFolder(AppFileType.Personal, actorId);
        await SaveAsync(file, folder);
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await scope.ServiceProvider.GetRequiredService<IFolderHierarchyLock>().AcquireAsync(ct);
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/folders/{folder.Id.Value}");
        request.Content = JsonContent.Create(new UpdateFolderRequest(
            "After",
            (changeType ? AppFileType.Avatar : AppFileType.Personal).ToString(),
            changeType ? null : Guid.NewGuid()));
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, actorId.ToString());
        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, AllUpdates);
        var update = Fixture.Client.SendAsync(request, ct);
        var fileUpdate = SendAsync(
            file.Id.Value,
            new UpdateFileRequest("after.txt", AppFileType.Personal.ToString(), actorId, folder.Id.Value),
            actorId,
            AllUpdates);
        bool waiting;

        try
        {
            waiting = await WaitForWritersAsync(db, ct);
        }
        finally
        {
            await transaction.RollbackAsync(ct);
        }
        using var updateResponse = await update;
        using var fileResponse = await fileUpdate;

        waiting.ShouldBeTrue();
        var stored = await ReadAsync(file.Id.Value);
        if (fileResponse.StatusCode == HttpStatusCode.NoContent)
        {
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            stored.FolderId.ShouldBe(folder.Id.Value);
        }
        else
        {
            fileResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            updateResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            stored.FolderId.ShouldBeNull();
        }
        stored.Name.ShouldBe(fileResponse.StatusCode == HttpStatusCode.NoContent ? "after.txt" : "before.txt");
        var read = scope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>();
        var savedFolder = await read.Set<FolderReadDbModel>().SingleAsync(item => item.Id == folder.Id.Value, ct);
        if (stored.FolderId is not null)
        {
            stored.Type.ShouldBe(savedFolder.AllowedFileType);
            stored.UserId.ShouldBe(savedFolder.UserId);
        }
    }

    [Fact(DisplayName = "PUT file should reject relocation when original upload is pending")]
    public async Task HandleAsync_Should_RejectRelocation_When_OriginalUploadIsPending()
    {
        var actorId = Guid.NewGuid();
        var file = CreateFile(AppFileType.Personal, actorId);
        await SaveAsync(file);

        using var response = await SendAsync(
            file.Id.Value,
            new UpdateFileRequest("after.txt", AppFileType.Avatar.ToString()),
            actorId,
            AllUpdates);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var stored = await ReadAsync(file.Id.Value);
        stored.Status.ShouldBe(AppFileStatus.PendingUpload);
        stored.Type.ShouldBe(AppFileType.Personal);
        stored.StorageKey.ShouldBe(file.StorageKey.Value);
    }

    [Theory(DisplayName = "Relocation worker should recover persisted intent when copy response was lost")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_RecoverPersistedIntent_When_CopyResponseWasLost(bool destinationDeleted)
    {
        var ct = TestContext.Current.CancellationToken;
        var actorId = Guid.NewGuid();
        var file = CreateFile(AppFileType.Personal, actorId);
        var destination = CreateFolder(AppFileType.Avatar, null);
        await UploadFileAsync(file);
        var oldKey = file.StorageKey;
        var oldVersion = file.VersionId!;
        file.Update(FileName.Create("relocated.txt").Value, FileType.Avatar, null, destination)
            .IsSuccess
            .ShouldBeTrue();
        var attemptId = file.OperationAttemptId!;
        var destinationKey = FileStorageKey.Create(id: file.Id, type: file.Type, userId: file.UserId).Value;
        await SaveAsync(file, destination);
        var pending = await ReadAsync(file.Id.Value);
        pending.Name.ShouldBe("relocated.txt");
        pending.Type.ShouldBe(AppFileType.Avatar);
        pending.UserId.ShouldBeNull();
        pending.FolderId.ShouldBe(destination.Id.Value);
        pending.OperationAttemptId.ShouldBe(attemptId.Value);
        pending.StorageKey.ShouldBe(oldKey.Value);
        pending.VersionId.ShouldBe(oldVersion.Value);
        using (var request = new HttpRequestMessage(HttpMethod.Get, $"{Route}/{file.Id.Value}/download-url"))
        {
            request.Headers.Add(TestAuthenticationHandler.UserIdHeader, actorId.ToString());
            request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, "file-manager.avatars.read");
            using var response = await Fixture.Client.SendAsync(request, ct);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var download = await response.Content.ReadFromJsonAsync<GetFileDownloadUrlResponse>(ct);
            download.ShouldNotBeNull();
            using var client = new HttpClient();
            (await client.GetByteArrayAsync(download.Url, ct)).ShouldBe([1, 2, 3, 4]);
        }
        string copiedVersion;
        await using (var scope = Fixture.CreateScope())
        {
            var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
            var copied = await storage.CopyAsync(
                oldKey.Value,
                oldVersion.Value,
                destinationKey.Value,
                file.ContentType!.Value,
                file.Size!.Value,
                new Dictionary<string, string>
                {
                    [FileMetadataNames.OperationAttemptId] = attemptId.Value.ToString()
                },
                ct);
            copiedVersion = copied.VersionId!;
            var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE file_manager.files SET updated_at = {DateTime.UnixEpoch} WHERE id = {file.Id.Value}",
                ct);
            if (destinationDeleted)
            {
                db.Remove(await db.Set<Folder>().SingleAsync(folder => folder.Id == destination.Id, ct));
                await db.SaveChangesAsync(ct);
            }
        }
        using (var blocked = await SendAsync(
            file.Id.Value,
            new UpdateFileRequest("blocked.txt", AppFileType.Avatar.ToString()),
            actorId,
            AllUpdates))
        {
            blocked.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        }
        await using (var scope = Fixture.CreateScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<IMediator>()
                .SendAsync(new ReconcileFileUploadsCommand(), ct);
            result.IsSuccess.ShouldBeTrue();
        }

        var stored = await ReadAsync(file.Id.Value);
        stored.Status.ShouldBe(AppFileStatus.Ready);
        stored.StorageKey.ShouldBe(destinationKey.Value);
        stored.VersionId.ShouldBe(copiedVersion);
        stored.Name.ShouldBe("relocated.txt");
        stored.FolderId.ShouldBe(destination.Id.Value);
        await using var verificationScope = Fixture.CreateScope();
        var storageAfter = verificationScope.ServiceProvider.GetRequiredService<IFileStorage>();
        var source = await storageAfter.GetMetadataAsync(oldKey.Value, oldVersion.Value, ct);
        source.ShouldNotBeNull();
        var domain = await verificationScope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>()
            .Set<File>()
            .SingleAsync(item => item.Id == file.Id, ct);
        domain.OperationAttemptId.ShouldBeNull();
        if (destinationDeleted)
        {
            await using (var scope = Fixture.CreateScope())
            {
                var result = await scope.ServiceProvider.GetRequiredService<IMediator>()
                    .SendAsync(new ReconcileFolderDeletionsCommand(), ct);
                result.IsSuccess.ShouldBeTrue();
            }
            await WaitForDeletingAsync(file.Id.Value, ct);
            await using (var scope = Fixture.CreateScope())
            {
                var result = await scope.ServiceProvider.GetRequiredService<IMediator>()
                    .SendAsync(new ReconcileFileUploadsCommand(), ct);
                result.IsSuccess.ShouldBeTrue();
            }

            (await ReadAsync(file.Id.Value)).DeletedAt.ShouldNotBeNull();
            (await storageAfter.GetMetadataAsync(destinationKey.Value, ct)).ShouldBeNull();
        }
    }

    private static File CreateFile(AppFileType type, Guid ownerId)
    {
        return File.Create(
            FileName.Create("before.txt").Value,
            type.ToDomain(),
            type == AppFileType.Personal ? UserId.Create(ownerId).Value : null)
            .Value;
    }

    private static Folder CreateFolder(AppFileType type, Guid? ownerId)
    {
        return Folder.Create(
            FolderName.Create("Documents").Value,
            type.ToDomain(),
            UserId.Create(ownerId).Value)
            .Value;
    }

    private static async Task<bool> WaitForWritersAsync(
        FileManagerWriteDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var waiting = await dbContext.Database.SqlQuery<int>(
                $"""
                SELECT COUNT(*)::int AS "Value"
                FROM pg_locks AS waiting
                JOIN pg_locks AS held
                    ON waiting.database = held.database
                    AND waiting.classid = held.classid
                    AND waiting.objid = held.objid
                    AND waiting.objsubid = held.objsubid
                WHERE waiting.locktype = 'advisory' AND NOT waiting.granted
                    AND held.locktype = 'advisory' AND held.granted AND held.pid = pg_backend_pid()
                """)
                .SingleAsync(cancellationToken);
            if (waiting >= 2)
            {
                return true;
            }
            await Task.Delay(10, cancellationToken);
        }
        return false;
    }

    private async Task WaitForDeletingAsync(Guid id, CancellationToken cancellationToken)
    {
        var deadline = TimeProvider.System.GetUtcNow().AddSeconds(20);
        while (TimeProvider.System.GetUtcNow() < deadline)
        {
            if ((await ReadAsync(id)).Status == AppFileStatus.Deleting)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
        }

        throw new TimeoutException("Folder deletion did not mark the relocated file for deletion.");
    }

    private async Task UploadFileAsync(File file)
    {
        await using var scope = Fixture.CreateScope();
        await using var content = new MemoryStream([1, 2, 3, 4]);
        var upload = await scope.ServiceProvider.GetRequiredService<IFileStorage>().UploadAsync(
            file.StorageKey.Value,
            content,
            "text/plain",
            System.Collections.ObjectModel.ReadOnlyDictionary<string, string>.Empty,
            TestContext.Current.CancellationToken);
        file.CompleteUpload(
            FileContentType.Create("text/plain").Value,
            FileSize.Create(4).Value,
            FileVersionId.Create(upload.VersionId).Value)
            .IsSuccess
            .ShouldBeTrue();
    }

    private async Task SaveAsync(File file, params Folder[] folders)
    {
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerWriteDbContext>();
        db.AddRange(folders);
        db.Add(file);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<FileReadDbModel> ReadAsync(Guid id)
    {
        await using var scope = Fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FileManagerReadDbContext>();
        return await db.Set<FileReadDbModel>().IgnoreQueryFilters().SingleAsync(
            file => file.Id == id,
            TestContext.Current.CancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(Guid id, object body, Guid? actorId, string permission)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"{Route}/{id}");
        request.Content = JsonContent.Create(body);
        if (actorId is { } value)
        {
            request.Headers.Add(TestAuthenticationHandler.UserIdHeader, value.ToString());
        }
        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permission);
        return await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
