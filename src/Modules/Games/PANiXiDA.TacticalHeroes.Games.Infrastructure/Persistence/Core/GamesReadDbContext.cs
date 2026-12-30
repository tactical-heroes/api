using Microsoft.EntityFrameworkCore;

using PANiXiDA.TacticalHeroes.Games.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Games.Infrastructure.Persistence.Core;

public sealed class GamesReadDbContext(
    DbContextOptions<GamesReadDbContext> options)
    : ReadDbContext<GamesReadDbContext>(options)
{
    protected override bool UseContextNameAsSchema => true;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<GameMode>().HaveConversion<string>();
        configurationBuilder.Properties<GameStatus>().HaveConversion<string>();
    }
}
