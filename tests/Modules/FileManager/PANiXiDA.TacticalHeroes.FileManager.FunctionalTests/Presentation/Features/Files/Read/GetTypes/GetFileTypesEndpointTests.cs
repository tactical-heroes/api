using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetTypes;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Files.Read.GetTypes;

public sealed class GetFileTypesEndpointTests(FunctionalTestFixture fixture) : FunctionalTestBase(fixture)
{
    [Fact(DisplayName = "File types should return type metadata when authenticated")]
    public async Task HandleAsync_Should_ReturnTypeMetadata_When_Authenticated()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/files/types");
        request.Headers.Add(TestAuthenticationHandler.UserIdHeader, Guid.NewGuid().ToString());

        using var response = await Fixture.Client.SendAsync(request, cancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var types = await response.Content.ReadFromJsonAsync<FileTypeResponse[]>(cancellationToken);
        types.ShouldNotBeNull();
        types.Select(type => (type.Code, type.OwnerRequired)).ShouldBe([("Personal", true), ("Avatar", false)]);
        types.ShouldAllBe(type => !string.IsNullOrWhiteSpace(type.DisplayName));
    }
}
