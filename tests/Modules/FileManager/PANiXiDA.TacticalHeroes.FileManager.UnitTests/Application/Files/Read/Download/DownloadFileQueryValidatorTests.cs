using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.Download;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Read.Download;

public sealed class DownloadFileQueryValidatorTests
{
    [Theory(DisplayName = "Download validator should validate the identifier when id validity varies")]
    [InlineData(false)]
    [InlineData(true)]
    public void Validate_Should_ValidateIdentifier_When_IdValidityVaries(bool valid)
    {
        var query = new DownloadFileQuery(valid ? Guid.NewGuid() : Guid.Empty);

        var result = new DownloadFileQueryValidator().Validate(query);

        result.IsValid.ShouldBe(valid);
        if (!valid)
        {
            result.Errors.ShouldContain(error => error.PropertyName == nameof(query.Id));
        }
    }
}
