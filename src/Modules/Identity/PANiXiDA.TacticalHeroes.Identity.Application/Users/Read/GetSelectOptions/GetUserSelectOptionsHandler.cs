using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.TacticalHeroes.Common.Authentication.Permissions;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Abstractions;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;

public sealed class GetUserSelectOptionsHandler(IUsersReadRepository usersReadRepository) :
    IQueryHandler<GetUserSelectOptionsQuery, Result<IReadOnlyList<UserSelectOptionReadModel>>>,
    IRequireAuthorization
{
    public static IReadOnlyCollection<string> AllPermissions { get; } = [Permissions.Identity.Users.Read.Code];

    public async Task<Result<IReadOnlyList<UserSelectOptionReadModel>>> HandleAsync(
        GetUserSelectOptionsQuery query,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<UserSelectOptionReadModel> options = await usersReadRepository.GetSelectOptionsAsync(
            filter: query.Filter,
            limit: query.Limit,
            cancellationToken: cancellationToken);

        return Result.Success(value: options);
    }
}
