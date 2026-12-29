using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Users.Read.GetSelectOptions;

[Mapper]
internal static partial class GetUserSelectOptionsMapper
{
    [MapPropertyFromSource(nameof(GetUserSelectOptionsQuery.Filter))]
    internal static partial GetUserSelectOptionsQuery ToQuery(
        GetUserSelectOptionsRequest request,
        LimitParameters limit);

    internal static partial IReadOnlyList<UserSelectOptionResponse> ToResponse(
        IReadOnlyList<UserSelectOptionReadModel> options);

    [MapProperty(nameof(GetUserSelectOptionsRequest.Search), nameof(UsersFilter.Email))]
    private static partial UsersFilter ToFilter(GetUserSelectOptionsRequest request);
}
