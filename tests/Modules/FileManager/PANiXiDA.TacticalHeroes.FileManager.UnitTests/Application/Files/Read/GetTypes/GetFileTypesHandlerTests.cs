using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Read.GetTypes;

public sealed class GetFileTypesHandlerTests
{
    [Fact(DisplayName = "File types handler should return the catalog when queried")]
    public async Task HandleAsync_Should_ReturnTheCatalog_When_Queried()
    {
        var user = Substitute.For<ICurrentUser>();
        var accessPolicy = new FileAccessPolicy(user);
        var handler = new GetFileTypesHandler(
            actions: new FileManagerActions(user, accessPolicy),
            foldersReadRepository: Substitute.For<IFoldersReadRepository>(),
            folderAccessPolicy: new FolderAccessPolicy(user, accessPolicy));
        var expected = new[]
        {
            new FileTypeReadModel(
                Type: FileType.Personal, DisplayName: "Личный", OwnerRequired: true, FixedOwnerId: null),
            new FileTypeReadModel(
                Type: FileType.Avatar, DisplayName: "Аватар", OwnerRequired: false, FixedOwnerId: null)
        };

        var result = await handler.HandleAsync(new GetFileTypesQuery(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(expected);
    }
}
