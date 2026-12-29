using Microsoft.AspNetCore.Http;

using PANiXiDA.Core.Application.Querying.Limiting;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetSelectOptions;

internal sealed class GetFolderSelectOptionsEndpoint : IEndpoint<FoldersEndpoints>
{
    public string Route { get; } = "/select-options";
    public string Name { get; } = "GetFolderSelectOptions";
    public string Summary { get; } = "Get folder select options";

    public void Map(EndpointMapBuilder builder)
    {
        builder.MapGet(builder.Route, HandleAsync)
            .Produces<IReadOnlyList<FolderSelectOptionResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        [AsParameters] GetFolderSelectOptionsRequest request,
        [AsParameters] LimitParameters limit,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.QueryAsync(
            GetFolderSelectOptionsMapper.ToQuery(
                request: request,
                limit: limit),
            cancellationToken);

        return result.ToHttpResult(onSuccess: options =>
            TypedResults.Ok(value: GetFolderSelectOptionsMapper.ToResponse(options: options)));
    }
}
