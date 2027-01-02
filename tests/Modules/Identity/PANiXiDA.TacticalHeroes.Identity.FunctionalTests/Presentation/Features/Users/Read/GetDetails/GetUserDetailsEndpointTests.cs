using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Identity.FunctionalTests.Presentation.Features.Users.Read.GetDetails;

[Collection(FunctionalTestCollectionDefinition.Name)]
public sealed class GetUserDetailsEndpointTests(FunctionalTestFixture fixture)
    : FunctionalTestBase(fixture)
{
    [Fact(DisplayName = "GET user details should return persisted user state when user exists")]
    public async Task GetUserDetails_Should_ReturnUser_When_UserExists()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = new UserApiTestClient(Fixture);
        var createdUser = await client.CreateAsync(request: null, cancellationToken: cancellationToken);

        var response = await client.GetDetailsAsync(createdUser.Id, cancellationToken);

        response.Id.ShouldBe(createdUser.Id);
        response.Email.ShouldBe("hero@example.com");
        response.UserName.ShouldBe("hero");
        response.IsConfirmed.ShouldBeTrue();
        response.Status.ShouldBe(nameof(UserStatus.Active));
    }
}
