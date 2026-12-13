namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Deferred.ReconcileVersions;

public sealed record ReconcileFileVersionsCommand(
    Guid FileId,
    string StorageKey,
    Guid OperationAttemptId) : ICommand<Result>;
