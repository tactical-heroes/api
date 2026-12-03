using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetList;
using PANiXiDA.TacticalHeroes.Identity.Domain.Users.Enumerations;

namespace PANiXiDA.TacticalHeroes.Identity.Infrastructure.Persistence.Features.Users.Read.GetList;

internal sealed partial class UserListItemReadModelSorting
    : IReadModelSorting<UserListItemReadModel>
{
    private static readonly EnumerationSortMapping<UserListItemReadModel, UserStatus> s_statusSort =
        new(item => item.Status);

    public static SortingParameters DefaultSorting { get; } =
        SortingParameters.Of(
            new SortField(nameof(UserListItemReadModel.Email)),
            new SortField(nameof(UserListItemReadModel.Id), SortDirection.Desc));
}
