using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Read.GetTypes;

public sealed class GetFileTypesHandlerTests
{
    [Fact(DisplayName = "File types handler should return the catalog when queried")]
    public async Task HandleAsync_Should_ReturnTheCatalog_When_Queried()
    {
        var handler = new GetFileTypesHandler();
        var expected = new[]
        {
            new FileTypeReadModel(Code: "Personal", DisplayName: FileType.Personal.DisplayName, OwnerRequired: true),
            new FileTypeReadModel(Code: "Avatar", DisplayName: FileType.Avatar.DisplayName, OwnerRequired: false)
        };

        var result = await handler.HandleAsync(new GetFileTypesQuery(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(expected);
    }
}
