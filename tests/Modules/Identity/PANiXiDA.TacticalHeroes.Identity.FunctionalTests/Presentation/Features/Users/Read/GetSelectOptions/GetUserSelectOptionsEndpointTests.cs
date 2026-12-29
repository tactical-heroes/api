using System.Net.Http.Headers;
using System.Text.Json;

using Microsoft.Extensions.Hosting;

using PANiXiDA.TacticalHeroes.Identity.FunctionalTests.Presentation.Features.OAuth;

namespace PANiXiDA.TacticalHeroes.Identity.FunctionalTests.Presentation.Features.Users.Read.GetSelectOptions;

[Collection(FunctionalTestCollectionDefinition.Name)]
public sealed class GetUserSelectOptionsEndpointTests(FunctionalTestFixture fixture)
    : FunctionalTestBase(fixture)
{
    private const string Route = "/api/v1/users/select-options";

    [Fact(DisplayName = "GetUserSelectOptions should require id and name when document is requested")]
    public async Task GetUserSelectOptions_Should_RequireIdAndName_When_DocumentIsRequested()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = Fixture.CreateClient(Environments.Development);

        using var response = await client.GetAsync("/openapi/identity-v1.json", cancellationToken);
        var document = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var schema = document.GetProperty("components").GetProperty("schemas").GetProperty("UserSelectOptionResponse");
        schema.GetProperty("required").EnumerateArray().Select(property => property.GetString())
            .ShouldBe(["id", "name"], ignoreOrder: true);
        schema.GetProperty("properties").EnumerateObject().Select(property => property.Name)
            .ShouldBe(["id", "name"], ignoreOrder: true);
    }

    [Fact(DisplayName = "GetUserSelectOptions should return matching user names when search and limit are supplied")]
    public async Task GetUserSelectOptions_Should_ReturnMatchingUserNames_When_SearchAndLimitAreSupplied()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = new UserApiTestClient(Fixture);
        await client.CreateAsync(
            UserApiTestClient.CreateDefaultRequest("second@example.com", "alpha"), cancellationToken);
        await client.CreateAsync(
            UserApiTestClient.CreateDefaultRequest("first@example.com", "third-second"), cancellationToken);
        var second = await client.CreateAsync(
            UserApiTestClient.CreateDefaultRequest("other@example.com", "second-hero"), cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Route}?search=%20ECON%20&limit=1");

        using var response = await OAuthServiceAccessTokenTestHelper.SendAsync(Fixture, request, cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var options = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        options.GetArrayLength().ShouldBe(1);
        options[0].GetProperty("id").GetGuid().ShouldBe(second.Id);
        options[0].GetProperty("name").GetString().ShouldBe("second-hero");
        options[0].EnumerateObject().Select(property => property.Name).ShouldBe(["id", "name"]);
    }

    [Theory(DisplayName = "GetUserSelectOptions should return bad request when parameters are invalid")]
    [InlineData("limit=201")]
    [InlineData("limit=0")]
    [InlineData("search=ab")]
    public async Task GetUserSelectOptions_Should_ReturnBadRequest_When_ParametersAreInvalid(string query)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Route}?{query}");

        using var response = await OAuthServiceAccessTokenTestHelper.SendAsync(
            Fixture, request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory(DisplayName = "GetUserSelectOptions should require read permission when authenticated")]
    [InlineData("unrelated", HttpStatusCode.Forbidden)]
    [InlineData("identity.users.read", HttpStatusCode.OK)]
    public async Task GetUserSelectOptions_Should_RequireReadPermission_When_Authenticated(
        string permission, HttpStatusCode expectedStatus)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var request = new HttpRequestMessage(HttpMethod.Get, Route);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            await OAuthServiceAccessTokenTestHelper.IssueAccessTokenAsync(
                Fixture,
                [permission],
                cancellationToken));

        using var response = await Client.SendAsync(request, cancellationToken);

        response.StatusCode.ShouldBe(expectedStatus, await response.Content.ReadAsStringAsync(cancellationToken));
    }
}
