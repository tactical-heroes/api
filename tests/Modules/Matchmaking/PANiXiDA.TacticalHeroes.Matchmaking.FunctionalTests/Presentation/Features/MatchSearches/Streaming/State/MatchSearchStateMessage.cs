using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.FunctionalTests.Presentation.Features.MatchSearches.Streaming.State;

public sealed record MatchSearchStateMessage(
    Guid? Id,
    MatchSearchStatus? Status,
    Guid? GameId,
    DateTimeOffset? QueuedAt,
    DateTimeOffset? ExpiresAt);
