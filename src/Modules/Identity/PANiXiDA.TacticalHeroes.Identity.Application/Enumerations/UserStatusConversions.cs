using DomainUserStatus = PANiXiDA.TacticalHeroes.Identity.Domain.Users.Enumerations.UserStatus;

namespace PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;

public static class UserStatusConversions
{
    public static Result<DomainUserStatus> ToDomainResult(this UserStatus value)
    {
        return Enum.IsDefined(value)
            ? Result.Success(value.ToDomain())
            : Result.Failure<DomainUserStatus>(
                Error.Validation($"User status '{value}' is invalid.")
                    .WithField(nameof(UserStatus)));
    }
}
