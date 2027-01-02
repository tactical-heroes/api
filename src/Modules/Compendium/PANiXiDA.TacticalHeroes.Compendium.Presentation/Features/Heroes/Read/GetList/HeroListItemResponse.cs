namespace PANiXiDA.TacticalHeroes.Compendium.Presentation.Features.Heroes.Read.GetList;

internal sealed record HeroListItemResponse(
    Guid Id,
    string Name,
    Guid FactionId,
    string FactionName);
