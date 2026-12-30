using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Write.Start;

public sealed record StartMatchSearchCommand(Guid BuildId, MatchmakingMode Mode) : ICommand<Result>;
