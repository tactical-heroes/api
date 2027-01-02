using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Domain.Files.Enumerations;

public sealed class FileStatusTests
{
    [Theory(DisplayName = "File status should allow metadata changes when status permits it")]
    [InlineData(nameof(FileStatus.PendingUpload), true)]
    [InlineData(nameof(FileStatus.Ready), true)]
    [InlineData(nameof(FileStatus.Deleting), false)]
    [InlineData(nameof(FileStatus.Updating), false)]
    [InlineData(nameof(FileStatus.Relocating), false)]
    public void CanEditMetadata_Should_AllowOperation_When_StatusPermitsIt(string name, bool expected)
    {
        var status = FileStatus.FromName(name);

        var allowed = status.CanEditMetadata();

        allowed.ShouldBe(expected);
    }

    [Theory(DisplayName = "File status should allow deletion when status permits it")]
    [InlineData(nameof(FileStatus.PendingUpload), true)]
    [InlineData(nameof(FileStatus.Ready), true)]
    [InlineData(nameof(FileStatus.Deleting), true)]
    [InlineData(nameof(FileStatus.Updating), false)]
    [InlineData(nameof(FileStatus.Relocating), false)]
    public void CanBeginDeletion_Should_AllowOperation_When_StatusPermitsIt(string name, bool expected)
    {
        var status = FileStatus.FromName(name);

        var allowed = status.CanBeginDeletion();

        allowed.ShouldBe(expected);
    }

    [Theory(DisplayName = "File status should allow content replacement when status permits it")]
    [InlineData(nameof(FileStatus.PendingUpload), false)]
    [InlineData(nameof(FileStatus.Ready), true)]
    [InlineData(nameof(FileStatus.Deleting), false)]
    [InlineData(nameof(FileStatus.Updating), false)]
    [InlineData(nameof(FileStatus.Relocating), false)]
    public void CanReplaceContent_Should_AllowOperation_When_StatusPermitsIt(string name, bool expected)
    {
        var status = FileStatus.FromName(name);

        var allowed = status.CanReplaceContent();

        allowed.ShouldBe(expected);
    }

    [Theory(DisplayName = "File status should allow download when status permits it")]
    [InlineData(nameof(FileStatus.PendingUpload), false)]
    [InlineData(nameof(FileStatus.Ready), true)]
    [InlineData(nameof(FileStatus.Deleting), false)]
    [InlineData(nameof(FileStatus.Updating), true)]
    [InlineData(nameof(FileStatus.Relocating), true)]
    public void CanDownload_Should_AllowOperation_When_StatusPermitsIt(string name, bool expected)
    {
        var status = FileStatus.FromName(name);

        var allowed = status.CanDownload();

        allowed.ShouldBe(expected);
    }

    [Fact(DisplayName = "File status should preserve identifier order when called")]
    public void GetAll_Should_ReturnValuesInIdOrder_When_Called()
    {
        var values = FileStatus.GetAll();

        FileStatus[] expected =
        [
            FileStatus.PendingUpload,
            FileStatus.Ready,
            FileStatus.Deleting,
            FileStatus.Updating,
            FileStatus.Relocating
        ];

        values.ShouldBe(expected);
    }

    [Theory(DisplayName = "File status should resolve known identifiers when id is known")]
    [InlineData(1, "PendingUpload")]
    [InlineData(2, "Ready")]
    [InlineData(3, "Deleting")]
    [InlineData(4, "Updating")]
    [InlineData(5, "Relocating")]
    public void FromId_Should_ReturnValue_When_IdIsKnown(int id, string name)
    {
        var value = FileStatus.FromId(id);

        value.Name.ShouldBe(name);
    }

    [Theory(DisplayName = "File status should reject unknown identifiers when id is unknown")]
    [InlineData(0)]
    [InlineData(6)]
    public void FromId_Should_Throw_When_IdIsUnknown(int id)
    {
        Action action = () => FileStatus.FromId(id);

        action.ShouldThrow<InvalidOperationException>();
    }

    [Fact(DisplayName = "File status should resolve trimmed names when name is known")]
    public void FromName_Should_ReturnValue_When_NameIsKnown()
    {
        var value = FileStatus.FromName("  PendingUpload  ");

        value.ShouldBe(FileStatus.PendingUpload);
    }

    [Fact(DisplayName = "File status should reject unknown names when name is unknown")]
    public void FromName_Should_Throw_When_NameIsUnknown()
    {
        Action action = () => FileStatus.FromName("Unknown");

        action.ShouldThrow<InvalidOperationException>();
    }

    [Theory(DisplayName = "File status lookup should report matches when id is provided")]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void TryFromId_Should_ReportMatch_When_IdIsProvided(int id, bool expected)
    {
        var found = FileStatus.TryFromId(id, out var value);

        found.ShouldBe(expected);
        (value is not null).ShouldBe(expected);
    }

    [Theory(DisplayName = "File status lookup should report matches when name is provided")]
    [InlineData("PendingUpload", true)]
    [InlineData("Unknown", false)]
    [InlineData("", false)]
    public void TryFromName_Should_ReportMatch_When_NameIsProvided(string name, bool expected)
    {
        var found = FileStatus.TryFromName(name, out var value);

        found.ShouldBe(expected);
        (value is not null).ShouldBe(expected);
    }

    [Fact(DisplayName = "File status should normalize known names when name is known")]
    public void Create_Should_ReturnValue_When_NameIsKnown()
    {
        var result = FileStatus.Create("  PendingUpload  ");

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(FileStatus.PendingUpload);
    }

    [Theory(DisplayName = "File status should reject missing names when name is empty")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_Should_ReturnValidationFailure_When_NameIsEmpty(string? name)
    {
        var result = FileStatus.Create(name!);

        result.ShouldHaveSingleError(ErrorType.Validation, "File status is required.")
            .ShouldHaveField(nameof(FileStatus));
    }

    [Theory(DisplayName = "File status should reject unknown names when name is unknown")]
    [InlineData("Unknown")]
    [InlineData("Deleted")]
    public void Create_Should_ReturnValidationFailure_When_NameIsUnknown(string name)
    {
        var result = FileStatus.Create(name);

        result.ShouldHaveSingleError(ErrorType.Validation, $"File status '{name}' is invalid.")
            .ShouldHaveField(nameof(FileStatus));
    }
}
