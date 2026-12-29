using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetDetails;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetList;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Abstractions;

public interface IUsersReadRepository : IReadRepository<Guid>
{
    Task<List<UserSelectOptionReadModel>> GetSelectOptionsAsync(
        UsersFilter filter,
        LimitParameters limit,
        CancellationToken cancellationToken);

    Task<PaginationResult<UserListItemReadModel>> GetPageAsync(
        UsersFilter filter,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters,
        CancellationToken cancellationToken);

    Task<UserDetailsReadModel?> GetDetailsByIdAsync(
        Guid id,
        CancellationToken cancellationToken);
}
