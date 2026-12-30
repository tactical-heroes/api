using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;
using PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Abstractions;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.Builds;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches.Abstractions;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches.ValueObjects;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.Players;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Write.Start;

public sealed class StartMatchSearchHandler(
    IMatchSearchesRepository matchSearchesRepository,
    IPlayersClient playersClient,
    IBuildsClient buildsClient,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    :
        ICommandHandler<StartMatchSearchCommand, Result>,
        IRequireAuthorization,
        IRequireTransaction
{
    public async Task<Result> HandleAsync(
        StartMatchSearchCommand command,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return Result.Failure(Error.Unauthorized("A user account is required."));
        }

        var buildId = BuildId.Create(command.BuildId);
        var modeValidation = Enum.IsDefined(command.Mode)
            ? Result.Success()
            : Result.Failure(Error.Validation("Unknown MatchmakingMode."));
        var validation = Result.Combine(buildId, modeValidation);
        if (validation.IsFailure)
        {
            return Result.Failure(validation.Errors);
        }

        var player = await playersClient.GetByUserIdAsync(userId, cancellationToken);
        if (player is null)
        {
            return Result.Failure(Error.NotFound("Player was not found."));
        }

        var playerId = PlayerId.Create(player.Id);
        if (playerId.IsFailure)
        {
            return Result.Failure(playerId.Errors);
        }

        var build = await buildsClient.GetByIdAsync(command.BuildId, cancellationToken);
        if (build is null || build.PlayerId != player.Id)
        {
            return Result.Failure(Error.NotFound("Build was not found."));
        }

        var existing = await matchSearchesRepository.GetActiveByPlayerIdAsync(playerId.Value, cancellationToken);
        if (existing is not null)
        {
            return Result.Failure(Error.Conflict("Player is already searching or playing."));
        }

        var now = MatchmakingTimestamp.Create(timeProvider.GetUtcNow());
        var created = MatchSearch.Create(
            playerId: playerId.Value,
            buildId: buildId.Value,
            rating: Rating.Create(player.Rating),
            mode: command.Mode.ToDomain(),
            queuedAt: now);
        if (created.IsFailure)
        {
            return Result.Failure(created.Errors);
        }

        matchSearchesRepository.Add(created.Value);

        return Result.Success();
    }
}
