using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;

namespace PANiXiDA.TacticalHeroes.Identity.UnitTests.Application.Users.Common.Filters;

public sealed class UsersFilterValidatorTests
{
    [Theory(DisplayName = "Validate should accept filter when email is omitted or partial")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("hero")]
    [InlineData(" hero ")]
    public void Validate_Should_AcceptFilter_When_EmailIsOmittedOrPartial(string? email)
    {
        var validator = new UsersFilterValidator();

        var result = validator.Validate(new UsersFilter(email));

        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should reject search when trimmed length is below the configured minimum")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" no ")]
    public void Validate_Should_RejectSearch_When_TrimmedLengthIsBelowTheConfiguredMinimum(string search)
    {
        var validator = new UsersFilterValidator(minSearchLength: 3);

        var result = validator.Validate(new UsersFilter(search));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Search");
    }

    [Theory(DisplayName = "Validate should check the email length when a search minimum is configured")]
    [InlineData(3, true)]
    [InlineData(320, true)]
    [InlineData(321, false)]
    public void Validate_Should_CheckTheEmailLength_When_ASearchMinimumIsConfigured(int length, bool valid)
    {
        var validator = new UsersFilterValidator(minSearchLength: 3);
        var search = " " + new string('a', length) + " ";

        var result = validator.Validate(new UsersFilter(search));

        result.IsValid.ShouldBe(valid);
    }
}
