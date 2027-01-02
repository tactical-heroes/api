using Microsoft.AspNetCore.Http;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetTypes;

internal sealed class GetFileTypesEndpoint : IEndpoint<FilesEndpoints>
{
    public string Route { get; } = "/types";
    public string Name { get; } = "GetFileTypes";
    public string Summary { get; } = "Get file types";

    public void Map(EndpointMapBuilder builder)
    {
        builder.MapGet(builder.Route, HandleAsync)
            .Produces<IReadOnlyList<FileTypeResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> HandleAsync(IMediator mediator, CancellationToken cancellationToken)
    {
        var result = await mediator.QueryAsync(GetFileTypesMapper.ToQuery(), cancellationToken);

        return result.ToHttpResult(onSuccess: types => TypedResults.Ok(GetFileTypesMapper.ToResponse(types)));
    }
}
