namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Auth.Write.ConfirmEmail;

internal sealed record ConfirmEmailRequest(
    Guid UserId,
    string EmailConfirmationToken);
