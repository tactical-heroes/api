using Microsoft.EntityFrameworkCore;

using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Core;

public sealed class FileManagerReadDbContext(
    DbContextOptions<FileManagerReadDbContext> options)
    : ReadDbContext<FileManagerReadDbContext>(options)
{
    protected override bool UseContextNameAsSchema => true;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<FileType>().HaveConversion<string>();
        configurationBuilder.Properties<FileStatus>().HaveConversion<string>();
    }
}
