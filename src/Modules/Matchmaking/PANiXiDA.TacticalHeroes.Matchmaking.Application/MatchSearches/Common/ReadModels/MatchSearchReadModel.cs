using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Common.ReadModels;

public sealed record MatchSearchReadModel(
    Guid? Id,
    MatchSearchStatus? Status,
    Guid? GameId,
    DateTimeOffset? QueuedAt,
    DateTimeOffset? ExpiresAt) : IReadModel;
