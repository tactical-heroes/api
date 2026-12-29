using PANiXiDA.TacticalHeroes.Identity.Domain.Users.ValueObjects;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;

public sealed class UsersFilterValidator : AbstractValidator<UsersFilter>
{
    public UsersFilterValidator(int? minSearchLength = null)
    {
        if (minSearchLength is { } minimum)
        {
            RuleFor(filter => filter.Email == null ? null : filter.Email.Trim())
                .Length(minimum, Email.MaxLength)
                .OverridePropertyName("Search");
        }
    }
}
