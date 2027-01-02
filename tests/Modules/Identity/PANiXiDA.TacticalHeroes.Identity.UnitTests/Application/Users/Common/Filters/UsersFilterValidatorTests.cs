using PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;
using PANiXiDA.TacticalHeroes.Identity.Domain.Users.ValueObjects;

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

        var result = validator.Validate(new UsersFilter(Email: email));

        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should reject search when trimmed length is below the minimum")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" no ")]
    public void Validate_Should_RejectSearch_When_TrimmedLengthIsBelowTheMinimum(string search)
    {
        var validator = new UsersFilterValidator();

        var result = validator.Validate(new UsersFilter(Search: search));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(UsersFilter.Search));
    }

    [Theory(DisplayName = "Validate should check the user name length when search is supplied")]
    [InlineData(3, true)]
    [InlineData(UserName.MaxLength, true)]
    [InlineData(UserName.MaxLength + 1, false)]
    public void Validate_Should_CheckTheUserNameLength_When_SearchIsSupplied(int length, bool valid)
    {
        var validator = new UsersFilterValidator();
        var search = " " + new string('a', length) + " ";

        var result = validator.Validate(new UsersFilter(Search: search));

        result.IsValid.ShouldBe(valid);
    }
}
