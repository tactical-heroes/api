using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Folders.Common.Filters;

public sealed class FolderContentsFilterValidatorTests
{
    [Theory(DisplayName = "Validate should check the folder id when the folder selector varies")]
    [InlineData("root", true)]
    [InlineData("folder", true)]
    [InlineData("empty", false)]
    public void Validate_Should_CheckFolderId_When_TheFolderSelectorVaries(string selector, bool valid)
    {
        Guid? id = selector switch
        {
            "root" => null,
            "folder" => Guid.NewGuid(),
            _ => Guid.Empty
        };
        var filter = new FolderContentsFilter(id);

        var result = new FolderContentsFilterValidator().Validate(filter);

        result.IsValid.ShouldBe(valid);
    }
}
