using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Abstractions;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetDetails;

namespace PANiXiDA.TacticalHeroes.Identity.UnitTests.Application.Users.Read.GetDetails;

public sealed class GetUserDetailsHandlerTests
{
    [Fact(DisplayName = "User details handler should return a user from the read repository when user exists")]
    public async Task HandleAsync_Should_ReturnUser_When_UserExists()
    {
        var userId = Guid.CreateVersion7();
        var readModel = new UserDetailsReadModel(
            userId,
            "hero@example.com",
            "hero",
            true,
            UserStatus.Active,
            "Активный",
            [],
            RoleIds: []);
        var usersReadRepository = Substitute.For<IUsersReadRepository>();
        usersReadRepository.GetDetailsByIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns(readModel);
        var handler = new GetUserDetailsHandler(usersReadRepository);

        var result = await handler.HandleAsync(
            new GetUserDetailsQuery(userId),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(readModel);
    }

    [Fact(DisplayName = "User details handler should return not found for a missing user when user does not exist")]
    public async Task HandleAsync_Should_ReturnNotFound_When_UserDoesNotExist()
    {
        var usersReadRepository = Substitute.For<IUsersReadRepository>();
        usersReadRepository.GetDetailsByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((UserDetailsReadModel?)null);
        var handler = new GetUserDetailsHandler(usersReadRepository);

        var result = await handler.HandleAsync(
            new GetUserDetailsQuery(Guid.CreateVersion7()),
            TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.NotFound, "User was not found.");
    }
}
