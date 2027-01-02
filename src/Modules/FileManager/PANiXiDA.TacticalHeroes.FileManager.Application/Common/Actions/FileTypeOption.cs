using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

public sealed record FileTypeOption(
    FileType Type,
    string DisplayName,
    bool OwnerRequired,
    Guid? FixedOwnerId);
