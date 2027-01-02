using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.ValueObjects;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Folders.Read.GetSelectOptions;

public sealed class GetFolderSelectOptionsEndpointTests(FunctionalTestFixture fixture) : FunctionalTestBase(fixture)
{
    private const string Route = "/api/v1/folders/select-options";

    [Theory(DisplayName = "GetFolderSelectOptions should restrict options before limiting when owner is scoped")]
    [InlineData("file-manager.personal-files.read.own", false)]
    [InlineData("file-manager.personal-files.read.all", true)]
    public async Task GetFolderSelectOptions_Should_RestrictOptionsBeforeLimiting_When_OwnerIsScoped(
        string permission, bool explicitOwner)
    {
        var owner = Guid.NewGuid();
        var parent = await AddFolderAsync("World maps", "Personal", owner);
        var child = parent.CreateChild(FolderName.Create("North").Value);
        await using (var scope = Fixture.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IFoldersRepository>().Add(child);
            await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext))
                .SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        await AddFolderAsync("A north", "Personal", Guid.NewGuid());
        await AddFolderAsync("B north", "Avatar", null);
        await AddFolderAsync("C north", "Personal", owner, deleted: true);
        var root = await AddFolderAsync("South north", "Personal", owner);
        await AddFolderAsync("Zulu north", "Personal", owner);
        var query = "?allowedFileType=Personal&search=%20NOR%20&limit=2";
        if (explicitOwner)
        {
            query += $"&userId={owner}";
        }

        using var response = await SendAsync(query, (explicitOwner ? Guid.NewGuid() : owner).ToString(), permission);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var options = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        options.GetArrayLength().ShouldBe(2);
        options[0].GetProperty("id").GetGuid().ShouldBe(root.Id.Value);
        options[0].GetProperty("name").GetString().ShouldBe("South north");
        options[1].GetProperty("id").GetGuid().ShouldBe(child.Id.Value);
        options[1].GetProperty("name").GetString().ShouldBe("World maps / North");
        options[1].EnumerateObject().Select(property => property.Name).ShouldBe(["id", "name"]);
    }

    [Fact(DisplayName = "GetFolderSelectOptions should deny access when another owner is requested without permission")]
    public async Task GetFolderSelectOptions_Should_DenyAccess_When_AnotherOwnerIsRequestedWithoutPermission()
    {
        using var response = await SendAsync(
            $"?allowedFileType=Personal&userId={Guid.NewGuid()}",
            Guid.NewGuid().ToString(),
            "file-manager.personal-files.read.own");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "GetFolderSelectOptions should return twenty options when limit is omitted")]
    public async Task GetFolderSelectOptions_Should_ReturnTwentyOptions_When_LimitIsOmitted()
    {
        for (int index = 0; index < 21; index++)
        {
            await AddFolderAsync($"Folder {index:D2}", "Avatar", null);
        }

        using var response = await SendAsync(
            "?allowedFileType=Avatar", Guid.NewGuid().ToString(), "file-manager.avatars.read");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var options = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        options.GetArrayLength().ShouldBe(20);
        options[0].GetProperty("name").GetString().ShouldBe("Folder 00");
        options[19].GetProperty("name").GetString().ShouldBe("Folder 19");
    }

    [Theory(DisplayName = "GetFolderSelectOptions should reject the request when parameters are invalid")]
    [InlineData("limit=201", HttpStatusCode.BadRequest)]
    [InlineData("search=%20", HttpStatusCode.BadRequest)]
    [InlineData("search=n", HttpStatusCode.BadRequest)]
    [InlineData("search=%20no%20", HttpStatusCode.BadRequest)]
    [InlineData("allowedFileType=Unknown", HttpStatusCode.InternalServerError)]
    [InlineData("userId=00000000-0000-0000-0000-000000000000", HttpStatusCode.BadRequest)]
    public async Task GetFolderSelectOptions_Should_RejectRequest_When_ParametersAreInvalid(
        string query,
        HttpStatusCode expectedStatus)
    {
        using var response = await SendAsync($"?{query}", Guid.NewGuid().ToString(), "file-manager.avatars.read");

        response.StatusCode.ShouldBe(expectedStatus);
    }

    private async Task<HttpResponseMessage> SendAsync(string query, string? subject, string permission)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Route + query);
        if (subject is not null)
        {
            request.Headers.Add(TestAuthenticationHandler.UserIdHeader, subject);
        }
        request.Headers.Add(TestAuthenticationHandler.PermissionsHeader, permission);
        return await Fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private async Task<Folder> AddFolderAsync(string name, string type, Guid? userId, bool deleted = false)
    {
        var folder = Folder.Create(
            FolderName.Create(name).Value,
            FileType.FromName(type),
            userId is { } owner ? UserId.Create(owner).Value : null).Value;
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFoldersRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(FileManagerWriteDbContext));
        repository.Add(folder);
        await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        if (deleted)
        {
            repository.Delete(folder);
            await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        }
        return folder;
    }
}
