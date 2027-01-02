namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Users.Read.GetStatuses;

internal sealed record UserStatusResponse(
    int Id,
    string Name,
    string DisplayName);
