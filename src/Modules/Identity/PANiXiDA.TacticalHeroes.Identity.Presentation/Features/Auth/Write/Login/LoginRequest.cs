namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Auth.Write.Login;

internal sealed record LoginRequest(
    string Email,
    string Password,
    string ReturnUrl);
