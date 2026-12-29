using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.Identity.Domain.Users.ValueObjects;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;

public sealed class GetUserSelectOptionsQueryValidator : AbstractValidator<GetUserSelectOptionsQuery>
{
    public GetUserSelectOptionsQueryValidator()
    {
        RuleFor(query => query.Limit)
            .NotNull()
            .SetValidator(new LimitParametersValidator());

        RuleFor(query => query.Filter)
            .NotNull();

        RuleFor(query => query.Filter.Email == null ? null : query.Filter.Email.Trim())
            .Length(3, Email.MaxLength)
            .When(query => query.Filter is not null)
            .OverridePropertyName("Search");
    }
}
