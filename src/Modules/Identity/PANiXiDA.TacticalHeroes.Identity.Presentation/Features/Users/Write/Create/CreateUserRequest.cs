using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;
using PANiXiDA.TacticalHeroes.Identity.Presentation.Common;

namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Users.Write.Create;

internal sealed record CreateUserRequest(
    string Email,
    string UserName,
    string Password,
    bool IsConfirmed,
    IReadOnlyCollection<Claim> Claims,
    UserStatus Status,
    IReadOnlyCollection<Guid> RoleIds);
