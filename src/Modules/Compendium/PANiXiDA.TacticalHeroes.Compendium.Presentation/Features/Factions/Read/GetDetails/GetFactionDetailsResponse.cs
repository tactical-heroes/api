namespace PANiXiDA.TacticalHeroes.Compendium.Presentation.Features.Factions.Read.GetDetails;

internal sealed record GetFactionDetailsResponse(
    Guid Id,
    string Name,
    string Description);
