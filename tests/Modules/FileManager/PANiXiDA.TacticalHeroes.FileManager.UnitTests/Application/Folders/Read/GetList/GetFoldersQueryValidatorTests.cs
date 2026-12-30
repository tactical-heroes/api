using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Read.GetList;

public sealed class GetFoldersQueryValidatorTests
{
    [Theory(DisplayName = "Folder list validator should accept query when type and paging are valid")]
    [InlineData(FileType.Personal)]
    [InlineData(FileType.Avatar)]
    [InlineData(null)]
    public void Validate_Should_AcceptQuery_When_TypeAndPagingAreValid(FileType? type)
    {
        var query = new GetFoldersQuery(
            new FoldersFilter(AllowedFileType: type),
            new PaginationParameters(),
            SortingParameters.None);

        var result = new GetFoldersQueryValidator().Validate(query);

        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Folder list validator should reject type when type is invalid")]
    [InlineData((FileType)0)]
    [InlineData((FileType)99)]
    public void Validate_Should_RejectType_When_TypeIsInvalid(FileType type)
    {
        var query = new GetFoldersQuery(
            new FoldersFilter(AllowedFileType: type),
            new PaginationParameters(),
            SortingParameters.None);

        var result = new GetFoldersQueryValidator().Validate(query);

        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("Filter.AllowedFileType");
    }

    [Fact(DisplayName = "Folder list validator should reject owner when user id is empty")]
    public void Validate_Should_RejectOwner_When_UserIdIsEmpty()
    {
        var query = new GetFoldersQuery(
            new FoldersFilter(UserId: Guid.Empty), new PaginationParameters(), SortingParameters.None);

        var result = new GetFoldersQueryValidator().Validate(query);

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Filter.UserId");
    }

    [Theory(DisplayName = "Folder list validator should reject paging when limits are exceeded")]
    [InlineData(0, 10, "PaginationParameters.PageNumber")]
    [InlineData(1, 201, "PaginationParameters.PageSize")]
    [InlineData(int.MaxValue, 2, "PaginationParameters.PageNumber")]
    public void Validate_Should_RejectPaging_When_LimitsAreExceeded(int number, int size, string property)
    {
        var query = new GetFoldersQuery(
            new FoldersFilter(AllowedFileType: FileType.Personal),
            new PaginationParameters(number, size),
            SortingParameters.None);

        var result = new GetFoldersQueryValidator().Validate(query);

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(property);
    }

    [Theory(DisplayName = "Folder list validator should reject sorting when field is not exposed")]
    [InlineData("StorageKey")]
    [InlineData("CreatedAt")]
    [InlineData("UserId")]
    public void Validate_Should_RejectSorting_When_FieldIsNotExposed(string field)
    {
        var query = new GetFoldersQuery(
            new FoldersFilter(AllowedFileType: FileType.Personal),
            new PaginationParameters(),
            SortingParameters.Ascending(field));

        var result = new GetFoldersQueryValidator().Validate(query);

        result.IsValid.ShouldBeFalse();
        result.Errors
            .ShouldContain(error => error.PropertyName.StartsWith("SortingParameters", StringComparison.Ordinal));
    }

    [Theory(DisplayName = "Validate should reject sorting when field is allowed file type display name")]
    [InlineData("AllowedFileTypeDisplayName")]
    [InlineData("allowedFileTypeDisplayName")]
    public void Validate_Should_RejectSorting_When_FieldIsAllowedFileTypeDisplayName(string field)
    {
        var sorting = SortingParameters.Of(new SortField("allowedFileType"), new SortField(field));
        var query = new GetFoldersQuery(new FoldersFilter(), new PaginationParameters(), sorting);

        var result = new GetFoldersQueryValidator().Validate(query);

        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("SortingParameters.Fields[1].Field");
        error.ErrorMessage.ShouldBe("Use 'allowedFileType' to sort folders by file type.");
    }

    [Theory(DisplayName = "Folder list validator should reject query when required parameters are absent")]
    [InlineData("Filter")]
    [InlineData("PaginationParameters")]
    [InlineData("SortingParameters")]
    public void Validate_Should_RejectQuery_When_RequiredParametersAreAbsent(string missing)
    {
        var query = new GetFoldersQuery(
            missing == "Filter" ? null! : new FoldersFilter(AllowedFileType: FileType.Personal),
            missing == "PaginationParameters" ? null! : new PaginationParameters(),
            missing == "SortingParameters" ? null! : SortingParameters.None);

        var result = new GetFoldersQueryValidator().Validate(query);

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(missing);
    }
}
