using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;
using PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Write.Start;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Presentation.Features.MatchSearches.Write.Start;

[Mapper]
internal static partial class StartMatchSearchMapper
{
    internal static partial StartMatchSearchCommand ToCommand(StartMatchSearchRequest request);

    private static MatchmakingMode ToMode(string code)
    {
        return Enum.TryParse<MatchmakingMode>(value: code, ignoreCase: true, result: out var mode)
            && string.Equals(a: Enum.GetName(mode), b: code.Trim(), comparisonType: StringComparison.OrdinalIgnoreCase)
            ? mode
            : default;
    }
}
