namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

public sealed record FileTypeOptionResponse(
    string Code,
    string DisplayName,
    bool OwnerRequired,
    Guid? FixedOwnerId);
