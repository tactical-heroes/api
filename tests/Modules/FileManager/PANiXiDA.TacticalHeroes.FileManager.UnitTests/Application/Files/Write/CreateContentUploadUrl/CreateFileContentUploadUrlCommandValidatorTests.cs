using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.CreateContentUploadUrl;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Write.CreateContentUploadUrl;

public sealed class CreateFileContentUploadUrlCommandValidatorTests
{
    [Fact(DisplayName = "Content upload URL validator should accept the request when metadata is valid")]
    public void Validate_Should_AcceptRequest_When_MetadataIsValid()
    {
        var command = new CreateFileContentUploadUrlCommand(Guid.NewGuid(), "text/plain", 1);

        var result = new CreateFileContentUploadUrlCommandValidator().Validate(command);

        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Content upload URL validator should report the field when metadata is invalid")]
    [InlineData("Id")]
    [InlineData("ContentType")]
    [InlineData("Size")]
    public void Validate_Should_ReportField_When_MetadataIsInvalid(string field)
    {
        var command = new CreateFileContentUploadUrlCommand(
            Id: field == "Id" ? Guid.Empty : Guid.NewGuid(),
            ContentType: field == "ContentType" ? "text/*" : "text/plain",
            Size: field == "Size" ? 0 : 1);

        var result = new CreateFileContentUploadUrlCommandValidator().Validate(command);

        result.IsValid.ShouldBeFalse();
        result.Errors.Select(error => error.PropertyName).ShouldBe([field]);
    }
}
