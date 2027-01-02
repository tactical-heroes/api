using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetTypes;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Files.Read.GetTypes;

public sealed class GetFileTypesEndpointTests(FunctionalTestFixture fixture) : FunctionalTestBase(fixture)
{
    private const string Route = "/api/v1/files/types";
    private const string ReadAll = "file-manager.personal-files.read.all";
    private const string ReadOwn = "file-manager.personal-files.read.own";
    private const string CreateAll = "file-manager.personal-files.create.all";
    private const string CreateOwn = "file-manager.personal-files.create.own";
    private const string UpdateAll = "file-manager.personal-files.update.all";
    private const string CreateAvatars = "file-manager.avatars.create";
    private const string UpdateAvatars = "file-manager.avatars.update";

    [Fact(DisplayName = "File types should return type metadata when authenticated")]
    public async Task HandleAsync_Should_ReturnTypeMetadata_When_Authenticated()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var request = new HttpRequestMessage(HttpMethod.Get, Route);
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, Guid.NewGuid().ToString());

        using var response = await Fixture.Client.SendAsync(request, cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var types = await response.Content.ReadFromJsonAsync<FileTypeResponse[]>(cancellationToken);
        types.ShouldNotBeNull();
        types.Select(type => (type.Code, type.OwnerRequired)).ShouldBe([("Personal", true), ("Avatar", false)]);
        types.ShouldAllBe(type => !string.IsNullOrWhiteSpace(type.DisplayName));
    }

    [Theory(DisplayName = "File types should expose allowed owners when the form operation is specified")]
    [InlineData("Create", CreateOwn + "," + CreateAvatars, true)]
    [InlineData("Update", UpdateAll + "," + UpdateAvatars, false)]
    public async Task HandleAsync_Should_ExposeAllowedOwners_When_TheFormOperationIsSpecified(
        string operation,
        string permissions,
        bool fixedOwner)
    {
        var userId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Route}?Operation={operation}");
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, userId.ToString());
        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permissions);

        using var response = await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var types = await response.Content.ReadFromJsonAsync<FileTypeResponse[]>(TestContext.Current.CancellationToken);
        types.ShouldNotBeNull();
        types.Select(type => (type.Code, type.OwnerRequired, type.FixedOwnerId))
            .ShouldBe([("Personal", true, fixedOwner ? userId : null), ("Avatar", false, null)]);
    }

    [Theory(DisplayName = "File types should enforce folder scope when creating inside a folder")]
    [InlineData(ReadAll + "," + CreateAll + "," + CreateAvatars, HttpStatusCode.OK, true)]
    [InlineData(ReadAll + "," + CreateOwn, HttpStatusCode.OK, false)]
    [InlineData(ReadOwn + "," + CreateAll, HttpStatusCode.NotFound, false)]
    public async Task HandleAsync_Should_EnforceFolderScope_When_CreatingInsideAFolder(
        string permissions,
        HttpStatusCode status,
        bool allowed)
    {
        var ownerId = Guid.NewGuid();
        var folder = Folder.Create(
            name: FolderName.Create("Documents").Value,
            allowedFileType: FileType.Personal,
            userId: UserId.Create(ownerId).Value).Value;
        await using (var scope = Fixture.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IFoldersRepository>().Add(folder);
            await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
                .SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        var query = $"?Operation=Create&FolderId={folder.Id.Value}";
        using var request = new HttpRequestMessage(HttpMethod.Get, Route + query);
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, Guid.NewGuid().ToString());
        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permissions);

        using var response = await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(status);
        if (status != HttpStatusCode.OK)
        {
            return;
        }

        var types = await response.Content.ReadFromJsonAsync<FileTypeResponse[]>(TestContext.Current.CancellationToken);
        types.ShouldNotBeNull();
        types.Select(type => (type.Code, type.OwnerRequired, type.FixedOwnerId))
            .ShouldBe(allowed ? [("Personal", true, ownerId)] : []);
    }

    [Theory(DisplayName = "File types should reject the query when the form context is invalid")]
    [InlineData("?Operation=Unknown")]
    [InlineData("?FolderId=11111111-1111-4111-8111-111111111111")]
    [InlineData("?Operation=Update&FolderId=11111111-1111-4111-8111-111111111111")]
    [InlineData("?Operation=Create&FolderId=00000000-0000-0000-0000-000000000000")]
    public async Task HandleAsync_Should_RejectQuery_When_TheFormContextIsInvalid(string query)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Route + query);
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, Guid.NewGuid().ToString());

        using var response = await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
