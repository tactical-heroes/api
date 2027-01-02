using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Read.GetTypes;

public sealed class GetFileTypesQueryValidatorTests
{
    [Fact(DisplayName = "File types validator should allow the query when it has no parameters")]
    public void Validate_Should_ReturnSuccess_When_ItHasNoParameters()
    {
        var validator = new GetFileTypesQueryValidator();

        var result = validator.Validate(new GetFileTypesQuery());

        result.IsValid.ShouldBeTrue();
    }
}
