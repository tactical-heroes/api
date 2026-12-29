using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;

public sealed class GetUserSelectOptionsQueryValidator : AbstractValidator<GetUserSelectOptionsQuery>
{
    public GetUserSelectOptionsQueryValidator()
    {
        RuleFor(query => query.Limit)
            .NotNull()
            .SetValidator(new LimitParametersValidator());

        RuleFor(query => query.Filter)
            .NotNull()
            .SetValidator(new UsersFilterValidator(minSearchLength: 3));
    }
}
