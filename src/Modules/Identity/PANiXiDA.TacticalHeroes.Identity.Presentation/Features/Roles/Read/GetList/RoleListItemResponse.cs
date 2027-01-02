namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Roles.Read.GetList;

internal sealed record RoleListItemResponse(
    Guid Id,
    string Name,
    bool IsDefault);
