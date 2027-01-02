using System.Text.Json;

using Microsoft.Extensions.Configuration;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.FunctionalTests.Presentation.Features.Files;

[Collection(FunctionalTestCollectionDefinition.Name)]
public sealed class FileManagerOpenApiDocumentTests(FunctionalTestFixture fixture)
{
    [Fact(DisplayName = "FileManager OpenAPI should expose type codes and action enums when enabled")]
    public async Task Get_Should_ExposeTypeCodesAndActionEnums_When_Enabled()
    {
        await using var factory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ScalarConfiguration:Enabled"] = "true" })));
        using var client = factory.CreateClient();

        var json = await client.GetStringAsync("/openapi/file-manager-v1.json", TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(json);
        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");
        schemas.TryGetProperty("FileType", out _).ShouldBeFalse();
        schemas.GetProperty(nameof(FileManagerAction)).GetProperty("enum").EnumerateArray()
            .Select(value => value.GetString())
            .ShouldBe(Enum.GetNames<FileManagerAction>(), ignoreOrder: true);
        schemas.GetProperty("FileTypeResponse").GetProperty("properties").EnumerateObject()
            .Select(property => property.Name)
            .ShouldBe(["code", "displayName", "ownerRequired", "fixedOwnerId"], ignoreOrder: true);
        string[] actionResponses =
            ["GetFoldersResponse", "GetFolderContentsResponse", "GetFolderDetailsResponse", "GetFileDetailsResponse"];
        foreach (var response in actionResponses)
        {
            var properties = schemas.GetProperty(response).GetProperty("properties");
            properties.TryGetProperty("typeOptions", out _).ShouldBeFalse();
        }
        schemas.GetProperty(nameof(FileStatus)).GetProperty("enum").EnumerateArray()
            .Select(value => value.GetString())
            .ShouldBe(FileStatus.GetAll().Select(status => status.Name), ignoreOrder: true);

        var paths = document.RootElement.GetProperty("paths");
        paths.GetProperty("/api/v1/files/types").GetProperty("get").GetProperty("parameters").EnumerateArray()
            .Select(parameter => parameter.GetProperty("name").GetString())
            .ShouldBe(["Operation", "FolderId"], ignoreOrder: true);
        var files = paths.GetProperty("/api/v1/files");
        var filter = files.GetProperty("get").GetProperty("parameters").EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == "Type");
        filter.GetProperty("schema").GetProperty("type").GetString().ShouldBe("string");
        var content = files.GetProperty("post").GetProperty("requestBody").GetProperty("content");
        var upload = content.GetProperty("multipart/form-data").GetProperty("schema").GetProperty("allOf");
        var type = upload.EnumerateArray()
            .Select(part => part.GetProperty("properties"))
            .Single(properties => properties.TryGetProperty("Type", out _));
        type.GetProperty("Type").GetProperty("type").GetString().ShouldBe("string");

        var folder = schemas.GetProperty("CreateFolderRequest").GetProperty("properties");
        folder.GetProperty("allowedFileType").GetProperty("type").GetString().ShouldBe("string");
        var details = schemas.GetProperty("GetFileDetailsResponse").GetProperty("properties");
        details.GetProperty("type").GetProperty("type").GetString().ShouldBe("string");
        details.GetProperty("actions").GetProperty("items").GetProperty("$ref").GetString()
            .ShouldBe("#/components/schemas/FileManagerAction");
        details.GetProperty("status").GetProperty("$ref").GetString().ShouldBe("#/components/schemas/FileStatus");
    }
}
