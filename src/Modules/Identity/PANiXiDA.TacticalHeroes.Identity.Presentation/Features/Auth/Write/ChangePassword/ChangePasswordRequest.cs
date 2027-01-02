namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Auth.Write.ChangePassword;

internal sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);
