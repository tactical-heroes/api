using PANiXiDA.TacticalHeroes.Games.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Games.Infrastructure.Persistence.Features.Games.Read.DbModels;

public sealed class GameReadDbModel : AuditableReadDbModel<Guid>
{
    public GameMode Mode { get; set; }
    public GameStatus Status { get; set; }
    public Guid? BattleId { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public bool? ResultIsDraw { get; set; }
    public Guid? ResultWinnerPlayerId { get; set; }

    public ICollection<GameParticipantReadDbModel> Participants { get; set; } = [];
}
