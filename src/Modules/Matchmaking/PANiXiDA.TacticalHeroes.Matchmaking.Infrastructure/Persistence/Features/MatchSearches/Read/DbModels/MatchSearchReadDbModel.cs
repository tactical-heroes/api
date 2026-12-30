using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Infrastructure.Persistence.Features.MatchSearches.Read.DbModels;

public sealed class MatchSearchReadDbModel : AuditableReadDbModel<Guid>
{
    public Guid PlayerId { get; set; }
    public Guid BuildId { get; set; }
    public Guid? GameId { get; set; }
    public int Rating { get; set; }
    public MatchmakingMode Mode { get; set; }
    public DateTimeOffset QueuedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public MatchSearchStatus Status { get; set; }
}
