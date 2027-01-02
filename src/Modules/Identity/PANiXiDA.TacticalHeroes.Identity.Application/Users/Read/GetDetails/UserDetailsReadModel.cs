using System.Security.Claims;

using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetDetails;

public sealed record UserDetailsReadModel(
    Guid Id,
    string Email,
    string UserName,
    bool IsConfirmed,
    UserStatus Status,
    string StatusDisplayName,
    IReadOnlyCollection<Claim> Claims,
    IReadOnlyCollection<Guid> RoleIds) : IReadModel
{
    public bool IsBlocked => Status == UserStatus.Blocked;
}
