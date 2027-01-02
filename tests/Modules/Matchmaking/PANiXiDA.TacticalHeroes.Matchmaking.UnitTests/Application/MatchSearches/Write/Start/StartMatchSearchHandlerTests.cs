using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Abstractions;
using PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Common.ReadModels;
using PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Write.Start;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches.Abstractions;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches.Enumerations;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.Players;

using static PANiXiDA.TacticalHeroes.Matchmaking.UnitTests.Matchmaking.MatchmakingTestData;

using AppMatchmakingMode = PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations.MatchmakingMode;

namespace PANiXiDA.TacticalHeroes.Matchmaking.UnitTests.Application.MatchSearches.Write.Start;

public sealed class StartMatchSearchHandlerTests
{
    [Fact(DisplayName = "Handler should use authenticated player and server rating when request is valid")]
    public async Task HandleAsync_Should_UseAuthenticatedPlayerAndServerRating_When_RequestIsValid()
    {
        var context = new HandlerContext();
        var cancellationToken = TestContext.Current.CancellationToken;

        var result = await context.Handler.HandleAsync(context.Command, cancellationToken);

        result.IsSuccess.ShouldBeTrue();
        context.Repository.Received(1).Add(
            Arg.Is<MatchSearch>(search =>
                search.Status == MatchSearchStatus.Searching
                    && search.QueuedAt.Value == At(300).Value
                    && search.ExpiresAt.Value == At(600).Value
                    && search.PlayerId.Value == context.Player.Id
                    && search.BuildId.Value == context.Command.BuildId
                    && search.Rating.Value == 1742
                    && search.GameId == null
                    && search.Mode == MatchmakingMode.RankedDuel));
        await context.Players.Received(1).GetByUserIdAsync(context.UserId, cancellationToken);
        await context.Builds.Received(1).GetByIdAsync(context.Command.BuildId, cancellationToken);
    }

    [Fact(DisplayName = "Handler should reject request when user id is missing")]
    public async Task HandleAsync_Should_RejectRequest_When_UserIdIsMissing()
    {
        var context = new HandlerContext();
        context.CurrentUser.UserId.Returns((Guid?)null);

        var result = await context.Handler.HandleAsync(context.Command, TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        await context.Players.DidNotReceiveWithAnyArgs()
            .GetByUserIdAsync(default, TestContext.Current.CancellationToken);
        context.Repository.DidNotReceiveWithAnyArgs().Add(null!);
    }

    [Fact(DisplayName = "Handler should reject request when command is invalid")]
    public async Task HandleAsync_Should_RejectRequest_When_CommandIsInvalid()
    {
        var context = new HandlerContext();

        var result = await context.Handler.HandleAsync(
            new StartMatchSearchCommand(Guid.Empty, (AppMatchmakingMode)99), TestContext.Current.CancellationToken);

        result.Errors.Count.ShouldBe(2);
        result.Errors.ShouldAllBe(error => error.Type == ErrorType.Validation);
        result.Errors.ShouldContain(error =>
            Equals(error.Metadata.GetValueOrDefault(Error.FieldMetadataKey), nameof(MatchmakingMode)));
        await context.Players.DidNotReceiveWithAnyArgs()
            .GetByUserIdAsync(default, TestContext.Current.CancellationToken);
        context.Repository.DidNotReceiveWithAnyArgs().Add(null!);
    }

    [Fact(DisplayName = "Handler should reject request when player does not exist")]
    public async Task HandleAsync_Should_RejectRequest_When_PlayerDoesNotExist()
    {
        var context = new HandlerContext();
        context.Players.GetByUserIdAsync(context.UserId, Arg.Any<CancellationToken>())
            .Returns((PlayerReadModel?)null);

        var result = await context.Handler.HandleAsync(context.Command, TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.NotFound);
        await context.Builds.DidNotReceiveWithAnyArgs()
            .GetByIdAsync(default, TestContext.Current.CancellationToken);
        context.Repository.DidNotReceiveWithAnyArgs().Add(null!);
    }

    [Fact(DisplayName = "Handler should reject request when player id is invalid")]
    public async Task HandleAsync_Should_RejectRequest_When_PlayerIdIsInvalid()
    {
        var context = new HandlerContext();
        context.Players.GetByUserIdAsync(context.UserId, Arg.Any<CancellationToken>())
            .Returns(new PlayerReadModel(Guid.Empty, context.Player.Rating));

        var result = await context.Handler.HandleAsync(context.Command, TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Validation);
        await context.Builds.DidNotReceiveWithAnyArgs()
            .GetByIdAsync(default, TestContext.Current.CancellationToken);
        await context.Repository.DidNotReceiveWithAnyArgs()
            .GetActiveByPlayerIdAsync(default, TestContext.Current.CancellationToken);
        context.Repository.DidNotReceiveWithAnyArgs().Add(null!);
    }

    [Theory(DisplayName = "Handler should reject request when build is unavailable")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_RejectRequest_When_BuildIsUnavailable(bool ownedByAnotherPlayer)
    {
        var context = new HandlerContext();
        context.Builds.GetByIdAsync(context.Command.BuildId, Arg.Any<CancellationToken>())
            .Returns(ownedByAnotherPlayer ? new BuildReadModel(context.Command.BuildId, Guid.CreateVersion7()) : null);

        var result = await context.Handler.HandleAsync(context.Command, TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.NotFound);
        await context.Repository.DidNotReceiveWithAnyArgs()
            .GetActiveByPlayerIdAsync(default, TestContext.Current.CancellationToken);
        context.Repository.DidNotReceiveWithAnyArgs().Add(null!);
    }

    [Theory(DisplayName = "Handler should reject request when player is occupied")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandleAsync_Should_RejectRequest_When_PlayerIsOccupied(bool matched)
    {
        var context = new HandlerContext();
        var search = CreateSearch(context.Player.Id, queuedAt: 1);
        if (matched)
        {
            search.Matched(At(2)).IsSuccess.ShouldBeTrue();
        }

        context.Repository.GetActiveByPlayerIdAsync(
            PlayerId.Create(context.Player.Id).Value, Arg.Any<CancellationToken>())
            .Returns(search);

        var result = await context.Handler.HandleAsync(context.Command, TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        search.Status.ShouldBe(matched ? MatchSearchStatus.Matched : MatchSearchStatus.Searching);
        context.Repository.DidNotReceiveWithAnyArgs().Add(null!);
        context.Repository.DidNotReceiveWithAnyArgs().Update(null!);
    }

    [Fact(DisplayName = "Handler should reject request when search reached deadline")]
    public async Task HandleAsync_Should_RejectRequest_When_SearchReachedDeadline()
    {
        var context = new HandlerContext();
        var search = CreateSearch(context.Player.Id);
        context.Repository.GetActiveByPlayerIdAsync(
            PlayerId.Create(context.Player.Id).Value, Arg.Any<CancellationToken>())
            .Returns(search);

        var result = await context.Handler.HandleAsync(context.Command, TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
        search.Status.ShouldBe(MatchSearchStatus.Searching);
        context.Repository.DidNotReceiveWithAnyArgs().Add(null!);
        context.Repository.DidNotReceiveWithAnyArgs().Update(null!);
    }

    private sealed class HandlerContext
    {
        public HandlerContext()
        {
            CurrentUser.UserId.Returns(UserId);
            Players.GetByUserIdAsync(UserId, Arg.Any<CancellationToken>()).Returns(Player);
            Builds.GetByIdAsync(Command.BuildId, Arg.Any<CancellationToken>())
                .Returns(new BuildReadModel(Command.BuildId, Player.Id));
            var clock = Substitute.For<TimeProvider>();
            clock.GetUtcNow().Returns(At(300).Value);
            Handler = new StartMatchSearchHandler(Repository, Players, Builds, CurrentUser, clock);
        }

        public Guid UserId { get; } = Guid.CreateVersion7();
        public PlayerReadModel Player { get; } = new(Guid.CreateVersion7(), 1742);
        public StartMatchSearchCommand Command { get; } = new(Guid.CreateVersion7(), AppMatchmakingMode.RankedDuel);
        public IMatchSearchesRepository Repository { get; } = Substitute.For<IMatchSearchesRepository>();
        public IPlayersClient Players { get; } = Substitute.For<IPlayersClient>();
        public IBuildsClient Builds { get; } = Substitute.For<IBuildsClient>();
        public ICurrentUser CurrentUser { get; } = Substitute.For<ICurrentUser>();
        public StartMatchSearchHandler Handler { get; }
    }
}
