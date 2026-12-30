using Microsoft.EntityFrameworkCore;

using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Infrastructure.Persistence.Core;

public sealed class MatchmakingReadDbContext(
    DbContextOptions<MatchmakingReadDbContext> options)
    : ReadDbContext<MatchmakingReadDbContext>(options)
{
    protected override bool UseContextNameAsSchema => true;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<MatchmakingMode>().HaveConversion<string>();
        configurationBuilder.Properties<MatchSearchStatus>().HaveConversion<string>();
    }
}
