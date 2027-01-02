using Microsoft.AspNetCore.Http;

using PANiXiDA.TacticalHeroes.Matchmaking.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Presentation.Features.MatchSearches.Write.Start;

internal sealed class StartMatchSearchEndpoint : IEndpoint<MatchSearchesEndpoints>
{
    public string Route { get; } = "/";
    public string Name { get; } = "StartMatchSearch";
    public string Summary { get; } = "Start match search";

    public void Map(EndpointMapBuilder builder)
    {
        builder.MapPost(builder.Route, HandleAsync)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        StartMatchSearchRequest request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        if (!Enum.GetNames<MatchmakingMode>().Contains(request.Mode?.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(request.Mode)] = ["Unknown matchmaking mode."]
            });
        }

        var result = await mediator.SendAsync(StartMatchSearchMapper.ToCommand(request), cancellationToken);

        return result.ToHttpResult(onSuccess: TypedResults.NoContent);
    }
}
