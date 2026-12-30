using System.Text.Json;

using Microsoft.Extensions.Configuration;

using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Files;

[Collection(FunctionalTestCollectionDefinition.Name)]
public sealed class FileManagerOpenApiDocumentTests(FunctionalTestFixture fixture)
{
    [Fact(DisplayName = "FileManager OpenAPI should reference file enums in requests and responses when enabled")]
    public async Task Get_Should_ReferenceFileEnumsInRequestsAndResponses_When_Enabled()
    {
        const string TypeReference = "#/components/schemas/FileType";
        await using var factory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ScalarConfiguration:Enabled"] = "true" })));
        using var client = factory.CreateClient();

        var json = await client.GetStringAsync("/openapi/file-manager-v1.json", TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(json);
        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");
        schemas.GetProperty(nameof(FileType)).GetProperty("enum").EnumerateArray()
            .Select(value => value.GetString())
            .ShouldBe(FileType.GetAll().Select(type => type.Name), ignoreOrder: true);
        schemas.GetProperty(nameof(FileStatus)).GetProperty("enum").EnumerateArray()
            .Select(value => value.GetString())
            .ShouldBe(FileStatus.GetAll().Select(status => status.Name), ignoreOrder: true);

        var files = document.RootElement.GetProperty("paths").GetProperty("/api/v1/files");
        var filter = files.GetProperty("get").GetProperty("parameters").EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "Type");
        filter.GetProperty("schema").GetProperty("$ref").GetString().ShouldBe(TypeReference);
        var content = files.GetProperty("post").GetProperty("requestBody").GetProperty("content");
        var upload = content.GetProperty("multipart/form-data").GetProperty("schema").GetProperty("allOf");
        var type = upload.EnumerateArray()
            .Select(part => part.GetProperty("properties"))
            .Single(properties => properties.TryGetProperty("Type", out _));
        type.GetProperty("Type").GetProperty("$ref").GetString().ShouldBe(TypeReference);

        var folder = schemas.GetProperty("CreateFolderRequest").GetProperty("properties");
        folder.GetProperty("allowedFileType").GetProperty("$ref").GetString().ShouldBe(TypeReference);
        var details = schemas.GetProperty("GetFileDetailsResponse").GetProperty("properties");
        details.GetProperty("type").GetProperty("$ref").GetString().ShouldBe(TypeReference);
        details.GetProperty("status").GetProperty("$ref").GetString().ShouldBe("#/components/schemas/FileStatus");
    }
}
