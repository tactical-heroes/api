using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Presentation.Features.MatchSearches.Write.Start;

internal sealed record StartMatchSearchRequest(Guid BuildId, MatchmakingMode Mode);
