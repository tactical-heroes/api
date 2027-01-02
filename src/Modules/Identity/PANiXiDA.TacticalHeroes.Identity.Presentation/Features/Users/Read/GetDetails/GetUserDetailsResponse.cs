using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;
using PANiXiDA.TacticalHeroes.Identity.Presentation.Common;

namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Users.Read.GetDetails;

internal sealed record GetUserDetailsResponse(
    Guid Id,
    string Email,
    string UserName,
    bool IsConfirmed,
    UserStatus Status,
    string StatusDisplayName,
    IReadOnlyCollection<Claim> Claims,
    IReadOnlyCollection<Guid> RoleIds);
