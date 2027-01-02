using PANiXiDA.TacticalHeroes.Identity.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Common;

internal static class UserStatusCodeMapper
{
    internal static UserStatus ToStatus(string code)
    {
        return Enum.TryParse<UserStatus>(value: code, ignoreCase: true, result: out var status)
            && string.Equals(
                a: Enum.GetName(status), b: code.Trim(), comparisonType: StringComparison.OrdinalIgnoreCase)
            ? status
            : default;
    }
}
