using System.Security.Claims;

using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Write.Create;

public sealed record CreateUserCommand(
    string Email,
    string UserName,
    string Password,
    bool IsConfirmed,
    IReadOnlyCollection<Claim> Claims,
    UserStatus Status,
    IReadOnlyCollection<Guid> RoleIds) : ICommand<Result<Guid>>;
