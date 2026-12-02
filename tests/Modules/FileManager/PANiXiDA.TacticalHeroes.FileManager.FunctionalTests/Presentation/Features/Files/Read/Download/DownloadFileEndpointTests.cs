using System.Collections.ObjectModel;

using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.Core.Application.Storage;

using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Files.Read.Download;

public sealed class DownloadFileEndpointTests(FunctionalTestFixture fixture) : FunctionalTestBase(fixture)
{
    [Theory(DisplayName = "Download should return the accepted version when newer bytes exist in storage")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_ReturnAcceptedVersion_When_NewerBytesExistInStorage(bool updating)
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var file = CreateFile(ownerId);
        byte[] bytes = [1, 2, 3, 4];
        await using var scope = Fixture.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await using var original = new MemoryStream(bytes);
        var uploaded = await storage.UploadAsync(
            key: file.StorageKey.Value,
            content: original,
            contentType: "text/plain",
            metadata: ReadOnlyDictionary<string, string>.Empty,
            cancellationToken: ct);
        file.CompleteUpload(
            contentType: FileContentType.Create("text/plain").Value,
            size: FileSize.Create(bytes.Length).Value,
            versionId: FileVersionId.Create(uploaded.VersionId).Value);
        if (updating)
        {
            file.BeginContentUpdate();
        }

        await StoreAsync(file);
        await using var replacement = new MemoryStream([9, 8, 7]);
        await storage.UploadAsync(
            key: file.StorageKey.Value,
            content: replacement,
            contentType: "application/octet-stream",
            cancellationToken: ct);

        using var response = await SendAsync(file.Id.Value, ownerId);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/plain");
        var disposition = response.Content.Headers.ContentDisposition;
        disposition.ShouldNotBeNull();
        disposition.DispositionType.ShouldBe("attachment");
        disposition.FileNameStar.ShouldBe(file.Name.Value);
        (await response.Content.ReadAsByteArrayAsync(ct)).ShouldBe(bytes);
    }

    [Theory(DisplayName = "Download should reject the request when the file is unavailable to the caller")]
    [InlineData("anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("foreign", HttpStatusCode.NotFound)]
    [InlineData("missing", HttpStatusCode.NotFound)]
    [InlineData("pending", HttpStatusCode.Conflict)]
    [InlineData("empty-id", HttpStatusCode.BadRequest)]
    public async Task HandleAsync_Should_RejectRequest_When_TheFileIsUnavailableToTheCaller(
        string scenario,
        HttpStatusCode expectedStatus)
    {
        var ownerId = Guid.NewGuid();
        var file = CreateFile(ownerId);
        await StoreAsync(file);
        var id = scenario switch
        {
            "missing" => Guid.NewGuid(),
            "empty-id" => Guid.Empty,
            _ => file.Id.Value
        };
        Guid? caller = scenario switch
        {
            "anonymous" => null,
            "foreign" => Guid.NewGuid(),
            _ => ownerId
        };

        using var response = await SendAsync(id, caller);

        response.StatusCode.ShouldBe(expectedStatus);
    }

    private static File CreateFile(Guid ownerId)
    {
        return File.Create(
            name: FileName.Create("отчёт 2026.txt").Value,
            type: FileType.Personal,
            userId: UserId.Create(ownerId).Value).Value;
    }

    private async Task StoreAsync(File file)
    {
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFilesRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext));
        repository.Add(file);
        await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(Guid id, Guid? userId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/files/{id}/download");
        if (userId is { } caller)
        {
            request.Headers.Add(TestAuthenticationHandler.UserIdHeader, caller.ToString());
        }

        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, "file-manager.personal-files.read.own");

        return await Fixture.Client.SendAsync(
            request: request,
            completionOption: HttpCompletionOption.ResponseHeadersRead,
            cancellationToken: TestContext.Current.CancellationToken);
    }
}
