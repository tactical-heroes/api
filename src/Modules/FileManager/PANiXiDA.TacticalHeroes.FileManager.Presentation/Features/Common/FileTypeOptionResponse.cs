using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

public sealed record FileTypeOptionResponse(
    string Code,
    string DisplayName,
    bool OwnerRequired,
    FileOwnerSelection OwnerSelection,
    Guid? OwnerId);
