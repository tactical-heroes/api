using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsQueryValidatorTests
{
    [Theory(DisplayName = "Validate should reject sorting when field is the type display name")]
    [InlineData("TypeDisplayName")]
    [InlineData("typeDisplayName")]
    public void Validate_Should_RejectSorting_When_FieldIsTheTypeDisplayName(string field)
    {
        var sorting = SortingParameters.Of(new SortField("type"), new SortField(field));
        var query = new GetFolderContentsQuery(new FolderContentsFilter(), new PaginationParameters(1, 20), sorting);

        var result = new GetFolderContentsQueryValidator().Validate(query);

        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("SortingParameters.Fields[1].Field");
        error.ErrorMessage.ShouldBe("Use 'type' to sort folder contents by type.");
    }

    [Theory(DisplayName = "Folder contents validator should validate the request when input varies")]
    [InlineData("valid")]
    [InlineData("root")]
    [InlineData("id")]
    [InlineData("page")]
    [InlineData("sorting")]
    public void Validate_Should_ValidateRequest_When_InputVaries(string scenario)
    {
        Guid? folderId = scenario switch
        {
            "id" => Guid.Empty,
            "root" => null,
            _ => Guid.NewGuid()
        };
        var query = new GetFolderContentsQuery(
            Filter: new FolderContentsFilter(folderId),
            PaginationParameters: new PaginationParameters(PageNumber: scenario == "page" ? 0 : 1),
            SortingParameters: SortingParameters.Ascending(
                scenario == "sorting" ? "Status" : nameof(FolderContentItemReadModel.UserId)));

        var result = new GetFolderContentsQueryValidator().Validate(query);

        var valid = scenario is "valid" or "root";
        result.IsValid.ShouldBe(valid);
        if (!valid)
        {
            var property = scenario switch
            {
                "id" => nameof(query.Filter),
                "page" => nameof(query.PaginationParameters),
                _ => nameof(query.SortingParameters)
            };
            result.Errors.ShouldContain(error => error.PropertyName.StartsWith(property, StringComparison.Ordinal));
        }
    }
}
