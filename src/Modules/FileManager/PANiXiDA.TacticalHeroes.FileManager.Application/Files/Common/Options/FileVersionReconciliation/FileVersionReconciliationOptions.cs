namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Options.FileVersionReconciliation;

public sealed class FileVersionReconciliationOptions
{
    public const string SectionName = $"{nameof(FileManager)}:VersionReconciliation";

    public TimeSpan InitialDelay { get; init; } = TimeSpan.FromMinutes(15);

    public TimeSpan RecheckInterval { get; init; } = TimeSpan.FromHours(6);
}
