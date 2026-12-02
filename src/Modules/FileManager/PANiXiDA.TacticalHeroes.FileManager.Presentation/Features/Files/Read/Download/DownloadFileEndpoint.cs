using System.Net.Mime;

using Microsoft.AspNetCore.Http;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.Download;

internal sealed class DownloadFileEndpoint : IEndpoint<FilesEndpoints>
{
    public string Route { get; } = FilesEndpoints.IdRoute + "/download";
    public string Name { get; } = "DownloadFile";
    public string Summary { get; } = "Download file";

    public void Map(EndpointMapBuilder builder)
    {
        builder.MapGet(builder.Route, HandleAsync)
            .Produces(statusCode: StatusCodes.Status200OK, contentType: MediaTypeNames.Application.Octet)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(Guid id, IMediator mediator, CancellationToken cancellationToken)
    {
        var result = await mediator.QueryAsync(DownloadFileMapper.ToQuery(id), cancellationToken);

        return result.ToHttpResult(onSuccess: download => TypedResults.File(
            fileStream: download.Content,
            contentType: download.ContentType,
            fileDownloadName: download.FileName));
    }
}
