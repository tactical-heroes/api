namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Auth.Write.ResetPassword;

internal sealed record ResetPasswordRequest(
    Guid UserId,
    string PasswordResetToken,
    string NewPassword);
