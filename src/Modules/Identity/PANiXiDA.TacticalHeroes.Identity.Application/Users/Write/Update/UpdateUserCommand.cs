using System.Security.Claims;

using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Write.Update;

public sealed record UpdateUserCommand(
    Guid Id,
    string Email,
    string UserName,
    bool IsConfirmed,
    IReadOnlyCollection<Claim> Claims,
    UserStatus Status,
    IReadOnlyCollection<Guid> RoleIds) : ICommand<Result>;
