using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetList;

public sealed record UserListItemReadModel(
    Guid Id,
    string Email,
    string UserName,
    bool IsConfirmed,
    UserStatus Status,
    string StatusDisplayName) : IReadModel;
