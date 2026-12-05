using Microsoft.AspNetCore.Http;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetRootContents;

internal sealed class GetRootFolderContentsEndpoint : IEndpoint<FoldersEndpoints>
{
    public string Route { get; } = "/root/contents";
    public string Name { get; } = "GetRootFolderContents";
    public string Summary { get; } = "Get a paginated list of root folder contents";

    public void Map(EndpointMapBuilder builder)
    {
        builder.MapGet(builder.Route, HandleAsync)
            .Produces<GetRootFolderContentsResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> HandleAsync(
        [AsParameters] PaginationParameters paginationParameters,
        [AsParameters] SortingParameters sortingParameters,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.QueryAsync(
            GetRootFolderContentsMapper.ToQuery(paginationParameters, sortingParameters),
            cancellationToken);

        return result.ToHttpResult(onSuccess: page => TypedResults.Ok(GetRootFolderContentsMapper.ToResponse(page)));
    }
}
