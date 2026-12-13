using PANiXiDA.TacticalHeroes.FileManager.Domain.Files;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Deferred.ReconcileVersions;

public sealed class ReconcileFileVersionsCommandValidator : AbstractValidator<ReconcileFileVersionsCommand>
{
    public ReconcileFileVersionsCommandValidator()
    {
        RuleFor(command => command.FileId)
            .MustBeValidDomainValue(FileId.Create);

        RuleFor(command => command.StorageKey)
            .MustBeValidDomainValue(FileStorageKey.Create);

        RuleFor(command => command.OperationAttemptId)
            .MustBeValidDomainValue(FileOperationAttemptId.Create);
    }
}
