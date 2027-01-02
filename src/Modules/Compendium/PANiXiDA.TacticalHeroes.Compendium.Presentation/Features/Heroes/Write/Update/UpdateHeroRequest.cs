namespace PANiXiDA.TacticalHeroes.Compendium.Presentation.Features.Heroes.Write.Update;

internal sealed record UpdateHeroRequest(
    string Name,
    string Description,
    int Attack,
    int Defense,
    int MinimumDamage,
    int MaximumDamage,
    double Initiative,
    int Morale,
    int Luck,
    Guid FactionId);
