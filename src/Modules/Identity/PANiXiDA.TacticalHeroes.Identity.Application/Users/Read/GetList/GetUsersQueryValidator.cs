using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetList;

public sealed class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersQueryValidator()
    {
        RuleFor(query => query.Filter)
            .NotNull()
            .SetValidator(new UsersFilterValidator());

        RuleFor(query => query.PaginationParameters)
            .NotNull()
            .SetValidator(new PaginationParametersValidator());

        RuleFor(query => query.SortingParameters)
            .NotNull()
            .SetValidator(new UserListItemReadModelSortingValidator());

        RuleForEach(query => query.SortingParameters.Fields)
            .ChildRules(field =>
            {
                field.RuleFor(criterion => criterion.Field)
                    .Must(name => !string.Equals(
                        name,
                        nameof(UserListItemReadModel.StatusDisplayName),
                        StringComparison.OrdinalIgnoreCase))
                    .WithMessage("Use 'status' to sort users by status.");
            })
            .When(query => query.SortingParameters?.Fields is not null);
    }
}
