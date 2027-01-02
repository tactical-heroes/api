using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Abstractions;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;

namespace PANiXiDA.TacticalHeroes.Identity.UnitTests.Application.Users.Read.GetSelectOptions;

public sealed class GetUserSelectOptionsHandlerTests
{
    [Fact(DisplayName = "HandleAsync should return repository options when repository succeeds")]
    public async Task HandleAsync_Should_ReturnRepositoryOptions_When_RepositorySucceeds()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repository = Substitute.For<IUsersReadRepository>();
        var filter = new UsersFilter(Search: "north");
        List<UserSelectOptionReadModel> options = [new(Guid.NewGuid(), "north-hero")];
        repository.GetSelectOptionsAsync(filter, new LimitParameters(10), cancellationToken).Returns(options);
        var handler = new GetUserSelectOptionsHandler(repository);

        var result = await handler.HandleAsync(
            new GetUserSelectOptionsQuery(filter, new LimitParameters(10)),
            cancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(options);
        await repository.Received(1).GetSelectOptionsAsync(filter, new LimitParameters(10), cancellationToken);
    }
}
