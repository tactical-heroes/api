using System.Security.Claims;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Abstractions;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;
using PANiXiDA.TacticalHeroes.Identity.Domain.Users.Abstractions;
using PANiXiDA.TacticalHeroes.Identity.Domain.Users.Enumerations;
using PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.DbModels;
using PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.GetList;
using PANiXiDA.TacticalHeroes.Identity.IntegrationTests.Users;

using SortDirection = PANiXiDA.Core.Application.Querying.Sorting.SortDirection;

namespace PANiXiDA.TacticalHeroes.Identity.IntegrationTests.Infrastructure.Persistence.Features.Users.Read;

public sealed class UsersReadRepositoryTests(IntegrationTestFixture fixture)
    : IntegrationTestBase(fixture)
{
    private const string Password = "StrongPassword1!";

    [Fact(DisplayName = "GetSelectOptionsAsync should limit sorted user names when search is supplied")]
    public async Task GetSelectOptionsAsync_Should_LimitSortedUserNames_When_SearchIsSupplied()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await AddUserAsync("north@example.com", "alpha", true, [], UserStatus.Active.Name, cancellationToken);
        await AddUserAsync("first@example.com", "zulu-north", true, [], UserStatus.Active.Name, cancellationToken);
        var first = await AddUserAsync(
            "second@example.com", "beta-north", true, [], UserStatus.Active.Name, cancellationToken);
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUsersReadRepository>();

        var options = await repository.GetSelectOptionsAsync(
            new UsersFilter(Search: " NORth "),
            new LimitParameters(1),
            cancellationToken);

        var option = options.ShouldHaveSingleItem();
        option.Id.ShouldBe(first);
        option.UserName.ShouldBe("beta-north");
    }

    [Fact(DisplayName = "GetDetailsByIdAsync should return user details when user exists")]
    public async Task GetDetailsByIdAsync_Should_ReturnDetails_When_UserExists()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var userId = await AddUserAsync(
            "details@example.com",
            "details-hero",
            isConfirmed: true,
            [new Claim("permission", "heroes.read")],
            UserStatus.Active.Name,
            cancellationToken);

        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUsersReadRepository>();
        var details = await repository.GetDetailsByIdAsync(userId, cancellationToken);

        details.ShouldNotBeNull();
        details.Email.ShouldBe("details@example.com");
        details.UserName.ShouldBe("details-hero");
        details.IsConfirmed.ShouldBeTrue();
        details.Status.ShouldBe(UserStatus.Active.Name);
        details.Claims.ShouldHaveSingleItem().Value.ShouldBe("heroes.read");
    }

    [Fact(DisplayName = "GetPageAsync should return a filtered page when email substring matches")]
    public async Task GetPageAsync_Should_ReturnFilteredPage_When_EmailSubstringMatches()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var firstUserId = await AddUserAsync(
            "first@example.com",
            "first-hero",
            isConfirmed: true,
            [],
            UserStatus.Active.Name,
            cancellationToken);
        await AddUserAsync(
            "second@example.com",
            "second-hero",
            isConfirmed: false,
            [],
            UserStatus.Blocked.Name,
            cancellationToken);

        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUsersReadRepository>();
        var page = await repository.GetPageAsync(
            new UsersFilter(Email: "IRST@"),
            new PaginationParameters(1, 20),
            SortingParameters.None,
            cancellationToken);

        page.TotalCount.ShouldBe(1);
        page.Items.ShouldHaveSingleItem().Id.ShouldBe(firstUserId);
    }

    [Theory(DisplayName = "GetPageAsync should apply enumeration sorting before pagination when sorted by status")]
    [InlineData(SortDirection.Asc, "b-active@example.com", "z-active@example.com")]
    [InlineData(SortDirection.Desc, "a-blocked@example.com", "b-active@example.com")]
    public async Task GetPageAsync_Should_ApplyEnumerationSorting_When_SortedByStatus(
        SortDirection direction,
        string firstEmail,
        string secondEmail)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await AddUserAsync(
            "z-active@example.com", "last-active", true, [], UserStatus.Active.Name, cancellationToken);
        await AddUserAsync(
            "b-active@example.com", "first-active", true, [], UserStatus.Active.Name, cancellationToken);
        await AddUserAsync(
            "a-blocked@example.com", "blocked-hero", true, [], UserStatus.Blocked.Name, cancellationToken);
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUsersReadRepository>();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityReadDbContext>();
        var filter = new UsersFilter();
        var sorting = SortingParameters.Of(new SortField("status", direction));
        var projection = UserListItemReadModelMapper.ProjectTo(dbContext.Set<UserReadDbModel>());

        var firstPage = await repository.GetPageAsync(
            filter, new PaginationParameters(1, 1), sorting, cancellationToken);
        var secondPage = await repository.GetPageAsync(
            filter, new PaginationParameters(2, 1), sorting, cancellationToken);
        var sql = UserListItemReadModelSorting.ApplySorting(projection, sorting).ToQueryString();

        firstPage.TotalCount.ShouldBe(3);
        firstPage.Items.ShouldHaveSingleItem().Email.ShouldBe(firstEmail);
        secondPage.Items.ShouldHaveSingleItem().Email.ShouldBe(secondEmail);
        sql.ShouldContain("ORDER BY CASE");
    }

    [Fact(DisplayName = "ExistsByIdAsync should return true for an existing user when user exists")]
    public async Task ExistsByIdAsync_Should_ReturnTrue_When_UserExists()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var userId = await AddUserAsync(
            "exists@example.com",
            "exists-hero",
            isConfirmed: true,
            [],
            UserStatus.Active.Name,
            cancellationToken);

        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUsersReadRepository>();

        (await repository.ExistsByIdAsync(userId, cancellationToken)).ShouldBeTrue();
    }

    [Fact(DisplayName = "AnyAsync should reflect whether users exist when called")]
    public async Task AnyAsync_Should_ReflectWhetherUsersExist_When_Called()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using (var emptyScope = Fixture.CreateScope())
        {
            var emptyRepository =
                emptyScope.ServiceProvider.GetRequiredService<IUsersReadRepository>();
            (await emptyRepository.AnyAsync(cancellationToken)).ShouldBeFalse();
        }

        await AddUserAsync(
            "any@example.com",
            "any-hero",
            isConfirmed: true,
            [],
            UserStatus.Active.Name,
            cancellationToken);

        await using var populatedScope = Fixture.CreateScope();
        var populatedRepository =
            populatedScope.ServiceProvider.GetRequiredService<IUsersReadRepository>();
        (await populatedRepository.AnyAsync(cancellationToken)).ShouldBeTrue();
    }

    private async Task<Guid> AddUserAsync(
        string email,
        string userName,
        bool isConfirmed,
        IReadOnlyCollection<Claim> claims,
        string status,
        CancellationToken cancellationToken)
    {
        await using var scope = Fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUsersRepository>();
        var result = await repository.AddAsync(
            IntegrationTestData.CreateUser(
                Guid.CreateVersion7(),
                email,
                isConfirmed,
                [],
                claims.Select(claim => (claim.Type, claim.Value)),
                userName,
                UserStatus.Create(status).Value),
            Password,
            cancellationToken);

        result.IsSuccess.ShouldBeTrue();

        return result.Value;
    }
}
