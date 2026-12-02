using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsQueryValidatorTests
{
    [Theory(DisplayName = "Folder contents validator should validate the request when input varies")]
    [InlineData("valid")]
    [InlineData("id")]
    [InlineData("page")]
    [InlineData("sorting")]
    public void Validate_Should_ValidateRequest_When_InputVaries(string scenario)
    {
        var query = new GetFolderContentsQuery(
            Id: scenario == "id" ? Guid.Empty : Guid.NewGuid(),
            PaginationParameters: new PaginationParameters(PageNumber: scenario == "page" ? 0 : 1),
            SortingParameters: SortingParameters.Ascending(
                scenario == "sorting" ? "StorageKey" : nameof(FolderContentItemReadModel.Name)));

        var result = new GetFolderContentsQueryValidator().Validate(query);

        result.IsValid.ShouldBe(scenario == "valid");
        if (scenario != "valid")
        {
            var property = scenario switch
            {
                "id" => nameof(query.Id),
                "page" => nameof(query.PaginationParameters),
                _ => nameof(query.SortingParameters)
            };
            result.Errors.ShouldContain(error => error.PropertyName.StartsWith(property, StringComparison.Ordinal));
        }
    }
}
