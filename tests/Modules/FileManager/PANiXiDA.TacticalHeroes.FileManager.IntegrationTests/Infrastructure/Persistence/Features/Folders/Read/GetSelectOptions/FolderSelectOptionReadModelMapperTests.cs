using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetSelectOptions;

namespace PANiXiDA.TacticalHeroes.FileManager.IntegrationTests.Infrastructure.Persistence.Features.Folders.Read
    .GetSelectOptions;

public sealed class FolderSelectOptionReadModelMapperTests
{
    [Fact(DisplayName = "ProjectTo should project option when folder exists")]
    public void ProjectTo_Should_ProjectOption_When_FolderExists()
    {
        var folder = new FolderReadDbModel
        {
            Id = Guid.NewGuid(),
            Name = "Northern Alliance",
            Parent = new FolderReadDbModel { Name = "Maps" }
        };

        var option = FolderSelectOptionReadModelMapper.ProjectTo(new[] { folder }.AsQueryable()).Single();

        option.Id.ShouldBe(folder.Id);
        option.Name.ShouldBe(folder.Name);
        option.ParentName.ShouldBe("Maps");
    }
}
