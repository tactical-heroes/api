namespace PANiXiDA.TacticalHeroes.Compendium.Presentation.Features.Units.Write.Create;

internal sealed record CreateUnitRequest(
    string Name,
    string Description,
    int Attack,
    int Defense,
    int Health,
    int MinimumDamage,
    int MaximumDamage,
    double Initiative,
    int Speed,
    int Morale,
    int Luck,
    Guid FactionId,
    int? Shots = null,
    int? RangedAttackRange = null);
