using PANiXiDA.TacticalHeroes.Identity.Domain.Users.ValueObjects;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;

public sealed class UsersFilterValidator : AbstractValidator<UsersFilter>
{
    public UsersFilterValidator()
    {
        RuleFor(filter => filter.Search == null ? null : filter.Search.Trim())
            .Length(3, UserName.MaxLength)
            .OverridePropertyName(nameof(UsersFilter.Search));
    }
}
