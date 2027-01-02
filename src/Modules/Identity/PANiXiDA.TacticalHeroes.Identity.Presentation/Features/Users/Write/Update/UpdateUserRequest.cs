using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;
using PANiXiDA.TacticalHeroes.Identity.Presentation.Common;

namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Users.Write.Update;

internal sealed record UpdateUserRequest(
    string Email,
    string UserName,
    bool IsConfirmed,
    IReadOnlyCollection<Claim> Claims,
    UserStatus Status,
    IReadOnlyCollection<Guid> RoleIds);
