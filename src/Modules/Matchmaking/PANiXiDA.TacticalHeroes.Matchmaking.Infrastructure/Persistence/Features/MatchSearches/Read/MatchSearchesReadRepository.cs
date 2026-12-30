using Microsoft.EntityFrameworkCore;

using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;
using PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Abstractions;
using PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Common.ReadModels;
using PANiXiDA.TacticalHeroes.Matchmaking.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.Matchmaking.Infrastructure.Persistence.Features.MatchSearches.Read.Common;
using PANiXiDA.TacticalHeroes.Matchmaking.Infrastructure.Persistence.Features.MatchSearches.Read.DbModels;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Infrastructure.Persistence.Features.MatchSearches.Read;

public sealed class MatchSearchesReadRepository(MatchmakingReadDbContext dbContext)
    :
        EfReadRepository<MatchmakingReadDbContext, Guid, MatchSearchReadDbModel>(dbContext),
        IMatchSearchesReadRepository
{
    public Task<MatchSearchReadModel?> GetStateByPlayerIdAsync(
        Guid playerId,
        CancellationToken cancellationToken)
    {
        var query = Query
            .AsNoTracking()
            .Where(search => search.PlayerId == playerId)
            .OrderByDescending(search => search.Status == MatchSearchStatus.Searching
                || search.Status == MatchSearchStatus.Matched)
            .ThenByDescending(search => search.CreatedAt)
            .ThenByDescending(search => search.Id);

        return MatchSearchReadModelMapper.ProjectTo(query).FirstOrDefaultAsync(cancellationToken);
    }
}
