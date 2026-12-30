using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Write.Create;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Write.Create;

public sealed class CreateFolderCommandValidatorTests
{
    [Theory(DisplayName = "Create folder validator should accept optional identifiers when command is valid")]
    [InlineData(FileType.Personal, false)]
    [InlineData(FileType.Personal, true)]
    [InlineData(FileType.Avatar, false)]
    [InlineData(FileType.Avatar, true)]
    public void Validate_Should_AcceptOptionalIdentifiers_When_CommandIsValid(FileType type, bool hasIdentifiers)
    {
        var command = new CreateFolderCommand(
            "Documents", type, hasIdentifiers ? Guid.NewGuid() : null, hasIdentifiers ? Guid.NewGuid() : null);

        var result = new CreateFolderCommandValidator().Validate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Create folder validator should report field errors when metadata is invalid")]
    [InlineData("", FileType.Personal, "Name")]
    [InlineData("../folder", FileType.Personal, "Name")]
    [InlineData("Documents", (FileType)0, "AllowedFileType")]
    [InlineData("Documents", (FileType)99, "AllowedFileType")]
    [InlineData("Documents", FileType.Personal, "UserId")]
    [InlineData("Documents", FileType.Personal, "ParentId")]
    public void Validate_Should_ReportFieldErrors_When_MetadataIsInvalid(string name, FileType type, string field)
    {
        var command = new CreateFolderCommand(
            name, type, field == "UserId" ? Guid.Empty : null, field == "ParentId" ? Guid.Empty : null);

        var result = new CreateFolderCommandValidator().Validate(command);

        result.IsValid.ShouldBeFalse();
        result.Errors.Select(error => error.PropertyName).ShouldBe([field]);
    }
}
