using Microsoft.AspNetCore.Http;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetList;

internal sealed class GetFoldersEndpoint : IEndpoint<FoldersEndpoints>
{
    public string Route { get; } = "/";
    public string Name { get; } = "GetFolders";
    public string Summary { get; } = "Get a paginated list of folders";

    public void Map(EndpointMapBuilder builder)
    {
        // The flat page also carries collection actions and file type options.
#pragma warning disable PHTTP017
        builder.MapGet(builder.Route, HandleAsync)
            .Produces<GetFoldersResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
#pragma warning restore PHTTP017
    }

    private static async Task<IResult> HandleAsync(
        [AsParameters] GetFoldersRequest request,
        [AsParameters] PaginationParameters paginationParameters,
        [AsParameters] SortingParameters sortingParameters,
        IMediator mediator,
        FileManagerActions actions,
        CancellationToken cancellationToken)
    {
        var result = await mediator.QueryAsync(
            GetFoldersMapper.ToQuery(
                request: request,
                paginationParameters: paginationParameters,
                sortingParameters: sortingParameters),
            cancellationToken);

        return result.ToHttpResult(onSuccess: page => TypedResults.Ok(GetFoldersMapper.ToResponse(page, actions)));
    }
}
