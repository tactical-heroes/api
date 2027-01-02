using Microsoft.AspNetCore.Http;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

internal sealed class GetFolderContentsEndpoint : IEndpoint<FoldersEndpoints>
{
    public string Route { get; } = "/contents";
    public string Name { get; } = "GetFolderContents";
    public string Summary { get; } = "Get the folder path and paginated root or folder contents";

    public void Map(EndpointMapBuilder builder)
    {
        builder.MapGet(builder.Route, HandleAsync)
            .Produces<GetFolderContentsResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        [AsParameters] GetFolderContentsRequest request,
        [AsParameters] PaginationParameters paginationParameters,
        [AsParameters] SortingParameters sortingParameters,
        IMediator mediator,
        FileManagerActions actions,
        CancellationToken cancellationToken)
    {
        var result = await mediator.QueryAsync(
            GetFolderContentsMapper.ToQuery(
                request: request,
                paginationParameters: paginationParameters,
                sortingParameters: sortingParameters),
            cancellationToken);

        return result.ToHttpResult(onSuccess: model =>
            TypedResults.Ok(GetFolderContentsMapper.ToResponse(model, actions)));
    }
}
