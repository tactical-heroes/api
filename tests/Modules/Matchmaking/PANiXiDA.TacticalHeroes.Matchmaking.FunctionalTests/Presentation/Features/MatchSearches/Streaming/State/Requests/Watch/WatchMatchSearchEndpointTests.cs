using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.Core.ResultPattern;

using PANiXiDA.TacticalHeroes.Builds.Domain.Builds.Abstractions;
using PANiXiDA.TacticalHeroes.Builds.Domain.Builds.ValueObjects;
using PANiXiDA.TacticalHeroes.Builds.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Abstractions;
using PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Common.ReadModels;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.Builds;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.Games;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches.Abstractions;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches.Enumerations;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches.Events;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches.ValueObjects;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.Players;
using PANiXiDA.TacticalHeroes.Matchmaking.Infrastructure.Persistence.Core;
using PANiXiDA.TacticalHeroes.Matchmaking.Presentation.Features.MatchSearches.Streaming.State.Notifications
    .StateChanged;
using PANiXiDA.TacticalHeroes.Players.Domain.Players.Abstractions;
using PANiXiDA.TacticalHeroes.Players.Domain.Users;
using PANiXiDA.TacticalHeroes.Players.Infrastructure.Persistence.Core;

using Wolverine;
using Wolverine.Tracking;

using AppMatchSearchStatus = PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations.MatchSearchStatus;
using Build = PANiXiDA.TacticalHeroes.Builds.Domain.Builds.Build;
using BuildPlayerId = PANiXiDA.TacticalHeroes.Builds.Domain.Players.PlayerId;
using Player = PANiXiDA.TacticalHeroes.Players.Domain.Players.Player;

namespace PANiXiDA.TacticalHeroes.Matchmaking.FunctionalTests.Presentation.Features.MatchSearches.Streaming.State
    .Requests.Watch;

[Collection(FunctionalTestCollectionDefinition.Name)]
public sealed class WatchMatchSearchEndpointTests(FunctionalTestFixture fixture)
{
    private const string Path = "/api/v1/match-searches/state";

    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(30);

    [Fact(DisplayName = "Endpoint should require authorization and upgrade when request is http")]
    public async Task Get_Should_RequireAuthorizationAndUpgrade_When_RequestIsHttp()
    {
        using var anonymous = await fixture.Client.GetAsync(Path, TestContext.Current.CancellationToken);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var negotiation = await fixture.Client.PostAsync(
            $"{Path}/negotiate?negotiateVersion=1", null, TestContext.Current.CancellationToken);
        negotiation.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var request = new HttpRequestMessage(HttpMethod.Get, Path);
        request.Headers.Add("X-Test-UserId", Guid.NewGuid().ToString());

        using var authenticated = await fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);

        authenticated.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory(DisplayName = "Hub should send the player not found error when no player profile exists")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConnectAsync_Should_SendPlayerNotFoundError_When_NoPlayerProfileExists(bool messagePack)
    {
        await using var socket = await ConnectAsync(Guid.NewGuid(), messagePack);

        var error = await socket.Closed.WaitAsync(s_timeout, TestContext.Current.CancellationToken);

        error.ShouldBeOfType<HubException>().Message.ShouldContain("Player was not found.");
    }

    [Theory(DisplayName = "Endpoint should send first search state over JSON and MessagePack when search starts")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConnectAsync_Should_SendFirstSearchState_When_SearchStarts(bool messagePack)
    {
        var player = await SeedPlayerAsync();
        var build = await SeedBuildAsync(player.Id.Value);
        var barrier = fixture.Services.GetRequiredService<MatchSearchSnapshotBarrier>();
        barrier.Arm();
        var connecting = MatchSearchHubClient.ConnectAsync(
            fixture.Factory, player.UserId.Value, messagePack, TestContext.Current.CancellationToken);
        try
        {
            await barrier.Reached.WaitAsync(s_timeout, TestContext.Current.CancellationToken);
        }
        finally
        {
            barrier.Release();
        }

        await using var socket = await connecting;

        await StartAsync(player, build);
        var state = await ReadAsync(socket);

        state.Id.ShouldNotBeNull();
        state.Status.ShouldBe(AppMatchSearchStatus.Searching);
    }

    [Fact(DisplayName = "Endpoint should stream and recover state when search changes")]
    public async Task ConnectAsync_Should_StreamAndRecoverState_When_SearchChanges()
    {
        var player = await SeedPlayerAsync();
        var build = await SeedBuildAsync(player.Id.Value);
        await StartAsync(player, build);
        await using var first = await ConnectAsync(player.UserId.Value);
        await using var second = await ConnectAsync(player.UserId.Value, messagePack: true);
        var searching = await ReadAsync(first);
        (await ReadAsync(second)).ShouldBe(searching);
        searching.Status.ShouldBe(AppMatchSearchStatus.Searching);
        searching.ExpiresAt.ShouldBe(searching.QueuedAt!.Value.AddMinutes(5));

        await CancelAsync(player, searching.Id!.Value);
        var cancelled = await ReadAsync(first, searching);
        (await ReadAsync(second, searching)).ShouldBe(cancelled);
        cancelled.Status.ShouldBe(AppMatchSearchStatus.Cancelled);

        await using var reconnected = await ConnectAsync(player.UserId.Value);
        (await ReadAsync(reconnected)).ShouldBe(cancelled);
        await StartAsync(player, build);
        var newer = await ReadAsync(first, cancelled);
        newer.Id.ShouldNotBe(searching.Id);
        var delayed = new MatchSearchStateChanged(searching.Id.Value, player.Id.Value, "Searching", null);
        await fixture.Services.TrackActivity()
            .ExecuteAndWaitAsync(context => context.PublishAsync(delayed).AsTask());
        await CancelAsync(player, newer.Id!.Value);
        var next = await ReadAsync(first, newer);
        next.Id.ShouldBe(newer.Id);
        next.Status.ShouldBe(AppMatchSearchStatus.Cancelled);
    }

    [Fact(DisplayName = "Endpoint should read only own state when another player has an active search")]
    public async Task ConnectAsync_Should_ReadOnlyOwnState_When_AnotherPlayerHasAnActiveSearch()
    {
        var owner = await SeedPlayerAsync();
        var other = await SeedPlayerAsync();
        var search = await SeedSearchAsync(owner.Id.Value);
        await SeedSearchAsync(other.Id.Value);
        await using var socket = await ConnectAsync(owner.UserId.Value);

        var state = await ReadAsync(socket);

        state.Status.ShouldBe(AppMatchSearchStatus.Searching);
        state.Id.ShouldBe(search.Id.Value);
        await using var scope = fixture.Services.CreateAsyncScope();
        var own = await scope.ServiceProvider.GetRequiredService<IMatchSearchesReadRepository>()
            .GetStateByPlayerIdAsync(owner.Id.Value, TestContext.Current.CancellationToken);
        own.ShouldNotBeNull();
        state.GameId.ShouldBe(own.GameId);
        state.QueuedAt.ShouldBe(own.QueuedAt);
        state.ExpiresAt.ShouldBe(own.ExpiresAt);
    }

    [Fact(DisplayName = "Endpoint should receive changes when commit races with snapshot")]
    public async Task ConnectAsync_Should_ReceiveChanges_When_CommitRacesWithSnapshot()
    {
        var player = await SeedPlayerAsync();
        var barrier = fixture.Services.GetRequiredService<MatchSearchSnapshotBarrier>();
        barrier.Arm();
        var connecting = ConnectAsync(player.UserId.Value);
        try
        {
            await barrier.Reached.WaitAsync(s_timeout, TestContext.Current.CancellationToken);
            await StartAsync(player, await SeedBuildAsync(player.Id.Value));
        }
        finally
        {
            barrier.Release();
        }

        await using var socket = await connecting;
        var state = await ReadAsync(socket);
        state.Status.ShouldBe(AppMatchSearchStatus.Searching);
    }

    [Fact(DisplayName = "Endpoint should stream domain transitions when match and game state change")]
    public async Task ConnectAsync_Should_StreamDomainTransitions_When_MatchAndGameStateChange()
    {
        var player = await SeedPlayerAsync();
        var search = await SeedSearchAsync(player.Id.Value);
        await using var socket = await ConnectAsync(player.UserId.Value);
        var previous = await ReadAsync(socket);
        var gameId = GameId.New();
        Func<MatchSearch, Result>[] transitions =
        [
            aggregate => aggregate.Matched(MatchmakingTimestamp.Create(DateTimeOffset.UtcNow)),
            aggregate => aggregate.AssignGame(gameId),
            aggregate => aggregate.Close()
        ];
        foreach (var transition in transitions)
        {
            await TransitionAsync(search.Id, transition);
            var state = await ReadAsync(socket, previous);
            previous = state;
        }

        previous.Status.ShouldBe(AppMatchSearchStatus.Closed);
        previous.GameId.ShouldBe(gameId.Value);
    }

    [Fact(DisplayName = "Endpoint should receive expiration when search expires")]
    public async Task ConnectAsync_Should_ReceiveExpiration_When_SearchExpires()
    {
        var player = await SeedPlayerAsync();
        var search = await SeedSearchAsync(player.Id.Value, expired: true);
        await using var socket = await ConnectAsync(player.UserId.Value);
        await ReadAsync(socket);

        var now = MatchmakingTimestamp.Create(DateTimeOffset.UtcNow);
        await TransitionAsync(search.Id, aggregate => aggregate.Expire(now));

        var state = await ReadAsync(socket);
        state.Status.ShouldBe(AppMatchSearchStatus.Expired);
        await using var reconnected = await ConnectAsync(player.UserId.Value);
        (await ReadAsync(reconnected)).ShouldBe(state);
    }

    [Theory(DisplayName = "Hub should deliver state when publication originates on another replica")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConnectAsync_Should_DeliverState_When_PublicationOriginatesOnAnotherReplica(bool messagePack)
    {
        var player = await SeedPlayerAsync();
        await SeedSearchAsync(player.Id.Value);
        await using var replica = new FunctionalTestWebApplicationFactory(false, false);
        using var replicaHttp = replica.CreateClient();
        await using var socket = await MatchSearchHubClient.ConnectAsync(
            replica, player.UserId.Value, messagePack, TestContext.Current.CancellationToken);
        await ReadAsync(socket);
        await using var notifierScope = fixture.Services.CreateAsyncScope();
        var notifier = notifierScope.ServiceProvider.GetRequiredService<IMatchSearchStateNotifier>();
        var queuedAt = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3));
        var expected = new MatchSearchReadModel(
            Guid.NewGuid(), AppMatchSearchStatus.Matched, Guid.NewGuid(), queuedAt, queuedAt.AddMinutes(5));

        await notifier.PublishAsync(player.Id.Value, expected, TestContext.Current.CancellationToken);

        var received = await ReadAsync(socket);
        received.ShouldBe(new MatchSearchStateResponse(
            expected.Id, expected.Status, expected.GameId, expected.QueuedAt, expected.ExpiresAt));
        received.QueuedAt!.Value.Offset.ShouldBe(queuedAt.Offset);
        received.ExpiresAt!.Value.Offset.ShouldBe(queuedAt.Offset);
    }

    private static async Task<MatchSearchStateResponse> ReadAsync(
        MatchSearchHubClient socket, MatchSearchStateResponse? previous = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(s_timeout);
        MatchSearchStateResponse state;
        do
        {
            state = await socket.ReadAsync(timeout.Token);
        }
        while (state == previous);

        return state;
    }

    private Task<MatchSearchHubClient> ConnectAsync(Guid userId, bool messagePack = false)
    {
        return MatchSearchHubClient.ConnectAsync(
            fixture.Factory, userId, messagePack, TestContext.Current.CancellationToken);
    }

    private async Task<Player> SeedPlayerAsync()
    {
        var player = Player.Create(UserId.New());
        await using var scope = fixture.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IPlayersRepository>().Add(player);
        await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(PlayersWriteDbContext))
            .SaveChangesAsync(TestContext.Current.CancellationToken);
        return player;
    }

    private async Task<Build> SeedBuildAsync(Guid playerId)
    {
        var build = Build.Create(BuildPlayerId.Create(playerId).Value, BuildName.Create("WebSocket build").Value);
        await using var scope = fixture.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IBuildsRepository>().Add(build);
        await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(BuildsWriteDbContext))
            .SaveChangesAsync(TestContext.Current.CancellationToken);
        return build;
    }

    private async Task<MatchSearch> SeedSearchAsync(Guid playerId, bool expired = false)
    {
        var search = MatchSearch.Create(
            PlayerId.Create(playerId).Value,
            BuildId.New(),
            Rating.Create(1500),
            MatchmakingMode.RankedDuel,
            MatchmakingTimestamp.Create(DateTimeOffset.UtcNow.AddMinutes(expired ? -6 : -1))).Value;
        await using var scope = fixture.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IMatchSearchesRepository>().Add(search);
        await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(MatchmakingWriteDbContext))
            .SaveChangesAsync(TestContext.Current.CancellationToken);
        return search;
    }

    private async Task StartAsync(Player player, Build build)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/match-searches");
        request.Headers.Add("X-Test-UserId", player.UserId.Value.ToString());
        request.Content = JsonContent.Create(new { buildId = build.Id.Value, mode = "RankedDuel" });
        using var response = await fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task CancelAsync(Player player, Guid searchId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/match-searches/{searchId}/cancel");
        request.Headers.Add("X-Test-UserId", player.UserId.Value.ToString());
        using var response = await fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private async Task TransitionAsync(MatchSearchId searchId, Func<MatchSearch, Result> transition)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var scope = fixture.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IMatchSearchesRepository>();
        var search = (await repository.GetByIdAsync(searchId, ct))!;
        transition(search).IsSuccess.ShouldBeTrue();
        repository.Update(search);
        await scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(typeof(MatchmakingWriteDbContext))
            .SaveChangesAsync(ct);
        var bus = fixture.Services.GetRequiredService<IMessageBus>();
        foreach (var changed in search.GetDomainEvents().OfType<MatchSearchStateChanged>())
        {
            await bus.PublishAsync(changed);
        }
    }
}
