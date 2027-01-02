namespace PANiXiDA.TacticalHeroes.Compendium.Presentation.Features.Units.Read.GetList;

internal sealed record UnitListItemResponse(
    Guid Id,
    string Name,
    Guid FactionId,
    string FactionName);
