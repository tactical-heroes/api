using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;

public sealed record FileTypeReadModel(
    FileType Type,
    string DisplayName,
    bool OwnerRequired,
    Guid? FixedOwnerId) : IReadModel
{
    internal static FileTypeReadModel ForType(FileType type, Guid? fixedOwnerId = null)
    {
        var domainType = type.ToDomain();
        return new FileTypeReadModel(
            Type: type,
            DisplayName: domainType.DisplayName,
            OwnerRequired: domainType.RequiresOwner,
            FixedOwnerId: fixedOwnerId);
    }
}
