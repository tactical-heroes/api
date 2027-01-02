using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Abstractions;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetList;

namespace PANiXiDA.TacticalHeroes.Identity.UnitTests.Application.Users.Read.GetList;

public sealed class GetUsersHandlerTests
{
    [Fact(
        DisplayName = "User list handler should return a filtered page from the read repository when repository succeeds")]
    public async Task HandleAsync_Should_ReturnPage_When_RepositorySucceeds()
    {
        var filter = new UsersFilter(Email: "hero@example.com");
        var pagination = new PaginationParameters(1, 20);
        var sorting = SortingParameters.None;
        var page = PaginationResult<UserListItemReadModel>.Create(
            [new UserListItemReadModel(
                Guid.CreateVersion7(),
                "hero@example.com",
                "hero",
                true,
                UserStatus.Active,
                "Активный")],
            1,
            20,
            1);
        var usersReadRepository = Substitute.For<IUsersReadRepository>();
        usersReadRepository.GetPageAsync(
            filter,
            pagination,
            sorting,
            Arg.Any<CancellationToken>())
            .Returns(page);
        var handler = new GetUsersHandler(usersReadRepository);
        var cancellationToken = TestContext.Current.CancellationToken;

        var result = await handler.HandleAsync(
            new GetUsersQuery(filter, pagination, sorting),
            cancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(page);
        await usersReadRepository.Received(1).GetPageAsync(
            filter,
            pagination,
            sorting,
            cancellationToken);
    }
}
