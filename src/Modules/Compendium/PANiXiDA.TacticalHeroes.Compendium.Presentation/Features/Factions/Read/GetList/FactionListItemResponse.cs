namespace PANiXiDA.TacticalHeroes.Compendium.Presentation.Features.Factions.Read.GetList;

internal sealed record FactionListItemResponse(
    Guid Id,
    string Name,
    string Description);
