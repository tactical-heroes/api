using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;
using PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetList;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Users.Read.GetList;

[Mapper(IncludedConstructors = MemberVisibility.All)]
internal static partial class GetUsersMapper
{
    [MapPropertyFromSource(nameof(GetUsersQuery.Filter))]
    internal static partial GetUsersQuery ToQuery(
        GetUsersRequest request,
        PaginationParameters paginationParameters,
        SortingParameters sortingParameters);

    internal static partial PaginationResult<UserListItemResponse> ToResponse(
        PaginationResult<UserListItemReadModel> page);

    [MapperRequiredMapping(RequiredMappingStrategy.Source)]
    private static partial UsersFilter ToFilter(GetUsersRequest request);
}
