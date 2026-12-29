using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;

namespace PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.GetSelectOptions;

internal sealed partial class UserSelectOptionReadModelSorting
    : IReadModelSorting<UserSelectOptionReadModel>
{
    public static SortingParameters DefaultSorting { get; } =
        SortingParameters.Of(
            new SortField(nameof(UserSelectOptionReadModel.UserName)),
            new SortField(nameof(UserSelectOptionReadModel.Id), SortDirection.Desc));
}
