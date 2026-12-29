using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;

public sealed record GetUserSelectOptionsQuery(UsersFilter Filter, LimitParameters Limit)
    : IQuery<Result<IReadOnlyList<UserSelectOptionReadModel>>>;
