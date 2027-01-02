using Microsoft.AspNetCore.Http;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetTypes;

internal sealed class GetFileTypesEndpoint : IEndpoint<FilesEndpoints>
{
    public string Route { get; } = "/types";
    public string Name { get; } = "GetFileTypes";
    public string Summary { get; } = "Get the file type catalog or the allowed types for a form";

    public void Map(EndpointMapBuilder builder)
    {
        builder.MapGet(builder.Route, HandleAsync)
            .Produces<IReadOnlyList<FileTypeResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        [AsParameters] GetFileTypesRequest request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.QueryAsync(GetFileTypesMapper.ToQuery(request), cancellationToken);

        return result.ToHttpResult(onSuccess: types => TypedResults.Ok(GetFileTypesMapper.ToResponse(types)));
    }
}
