using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetRootContents;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Read.GetRootContents;

public sealed class GetRootFolderContentsQueryValidatorTests
{
    [Theory(DisplayName = "Root contents validator should check sorting when the field varies")]
    [InlineData("Name", true)]
    [InlineData("UserId", true)]
    [InlineData("TypeDisplayName", false)]
    public void Validate_Should_CheckSorting_When_TheFieldVaries(string field, bool valid)
    {
        var query = new GetRootFolderContentsQuery(
            new PaginationParameters(),
            SortingParameters.Ascending(field));

        var result = new GetRootFolderContentsQueryValidator().Validate(query);

        result.IsValid.ShouldBe(valid);
    }
}
