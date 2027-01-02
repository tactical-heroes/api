namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Auth.Write.Register;

internal sealed record RegisterUserRequest(
    string Email,
    string UserName,
    string Password);
