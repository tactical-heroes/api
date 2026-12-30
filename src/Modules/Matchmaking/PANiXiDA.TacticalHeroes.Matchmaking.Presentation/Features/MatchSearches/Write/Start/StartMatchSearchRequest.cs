using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Presentation.Features.MatchSearches.Write.Start;

public sealed record StartMatchSearchRequest(Guid BuildId, MatchmakingMode Mode);
