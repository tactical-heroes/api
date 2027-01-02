using Asp.Versioning;

using Microsoft.AspNetCore.SignalR;

using PANiXiDA.Core.Presentation.SignalR.Helpers;
using PANiXiDA.Core.Presentation.SignalR.Hubs;

using PANiXiDA.TacticalHeroes.Matchmaking.Presentation.Features.MatchSearches.Streaming.State.Requests.Watch;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Presentation.Features.MatchSearches.Streaming.State;

internal sealed class MatchSearchHub(IMediator mediator) : Hub<IMatchSearchClient>, IDocumentedHubEndpoint
{
    public const string Route = "/api/v1/match-searches/state";

    public static string Name => "matchmaking";

    public static string Summary => "Matchmaking SignalR";

    public static ApiVersion ApiVersion => new(1, 0);

    public static HubEndpointConventionBuilder Map(HubMapBuilder hubs)
    {
        return hubs.MapHub<MatchSearchHub>(Route).RequireAuthorization();
    }

    public override async Task OnConnectedAsync()
    {
        var result = await mediator.SendAsync(
            WatchMatchSearchMapper.ToCommand(Context.ConnectionId), Context.ConnectionAborted);
        result.ThrowIfFailure();

        await base.OnConnectedAsync();
    }

    internal static string PlayerGroup(Guid playerId) => $"player:{playerId:N}";
}
