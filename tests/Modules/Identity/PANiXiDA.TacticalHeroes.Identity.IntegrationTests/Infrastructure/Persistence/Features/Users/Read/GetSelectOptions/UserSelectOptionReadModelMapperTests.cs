using PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.DbModels;
using PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.GetSelectOptions;

namespace PANiXiDA.TacticalHeroes.Identity.IntegrationTests.Infrastructure.Persistence.Features.Users.Read
    .GetSelectOptions;

public sealed class UserSelectOptionReadModelMapperTests
{
    [Fact(DisplayName = "ProjectTo should project option when user exists")]
    public void ProjectTo_Should_ProjectOption_When_UserExists()
    {
        var user = new UserReadDbModel
        {
            Id = Guid.NewGuid(),
            UserName = "north-hero",
            Email = "north@example.com"
        };

        var option = UserSelectOptionReadModelMapper.ProjectTo(new[] { user }.AsQueryable()).Single();

        option.Id.ShouldBe(user.Id);
        option.UserName.ShouldBe(user.UserName);
    }
}
