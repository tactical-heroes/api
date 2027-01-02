using System.Diagnostics.CodeAnalysis;

using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Presentation.Features.MatchSearches.Streaming.State.Notifications
    .StateChanged;

[SuppressMessage("PHttp", "PHTTP018", Justification = "Public SignalR client and MessagePack contract.")]
public sealed record MatchSearchStateResponse(
    Guid? Id,
    MatchSearchStatus? Status,
    Guid? GameId,
    DateTimeOffset? QueuedAt,
    DateTimeOffset? ExpiresAt);
