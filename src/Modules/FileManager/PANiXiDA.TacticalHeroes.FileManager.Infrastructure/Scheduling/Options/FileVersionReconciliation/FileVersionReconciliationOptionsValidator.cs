using Microsoft.Extensions.Options;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Options.FileVersionReconciliation;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Scheduling.Options.FileVersionReconciliation;

public sealed class FileVersionReconciliationOptionsValidator : IValidateOptions<FileVersionReconciliationOptions>
{
    public ValidateOptionsResult Validate(string? name, FileVersionReconciliationOptions options)
    {
        if (options.CheckCount <= 0)
        {
            return ValidateOptionsResult.Fail("File version reconciliation check count must be positive.");
        }

        return options.InitialDelay > TimeSpan.Zero && options.RecheckInterval > TimeSpan.Zero
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("File version reconciliation delays must be positive.");
    }
}
