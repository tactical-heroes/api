namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;

internal readonly record struct FileOwnerAccess(Guid? FixedOwnerId)
{
    internal bool Allows(Guid? ownerId)
    {
        return FixedOwnerId is null || FixedOwnerId == ownerId;
    }
}
