using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Deferred.ReconcileVersions;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Deferred.ReconcileVersions;

public sealed class ReconcileFileVersionsCommandValidatorTests
{
    [Theory(DisplayName = "Version reconciliation validator should validate identity when command values vary")]
    [InlineData(true)]
    [InlineData(false)]
    public void Validate_Should_ValidateIdentity_When_CommandValuesVary(bool valid)
    {
        var command = new ReconcileFileVersionsCommand(
            valid ? Guid.NewGuid() : Guid.Empty,
            valid ? "avatar/file" : "",
            valid ? Guid.NewGuid() : Guid.Empty);

        var result = new ReconcileFileVersionsCommandValidator().Validate(command);

        result.IsValid.ShouldBe(valid);
    }
}
