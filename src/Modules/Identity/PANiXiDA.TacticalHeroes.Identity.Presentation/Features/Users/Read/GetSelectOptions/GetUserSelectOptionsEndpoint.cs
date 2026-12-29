using Microsoft.AspNetCore.Http;

using PANiXiDA.Core.Application.Querying.Limiting;

namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Users.Read.GetSelectOptions;

internal sealed class GetUserSelectOptionsEndpoint : IEndpoint<UsersEndpoints>
{
    public string Route { get; } = "/select-options";
    public string Name { get; } = "GetUserSelectOptions";
    public string Summary { get; } = "Get user select options";

    public void Map(EndpointMapBuilder builder)
    {
        builder.MapGet(builder.Route, HandleAsync)
            .Produces<IReadOnlyList<UserSelectOptionResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        [AsParameters] GetUserSelectOptionsRequest request,
        [AsParameters] LimitParameters limit,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.QueryAsync(
            GetUserSelectOptionsMapper.ToQuery(
                request: request,
                limit: limit),
            cancellationToken);

        return result.ToHttpResult(onSuccess: options =>
            TypedResults.Ok(value: GetUserSelectOptionsMapper.ToResponse(options: options)));
    }
}
