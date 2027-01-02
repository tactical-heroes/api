using Microsoft.AspNetCore.Http;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.CreateContentUploadUrl;

internal sealed class CreateFileContentUploadUrlEndpoint : IEndpoint<FilesEndpoints>
{
    public string Route { get; } = FilesEndpoints.IdRoute + "/content/upload-url";
    public string Name { get; } = "CreateFileContentUploadUrl";
    public string Summary { get; } = "Create file content replacement upload URL";

    public void Map(EndpointMapBuilder builder)
    {
        builder.MapPost(builder.Route, HandleAsync)
            .Produces<CreateFileContentUploadUrlResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        CreateFileContentUploadUrlRequest request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var result = await mediator.SendAsync(
            CreateFileContentUploadUrlMapper.ToCommand(request, id), cancellationToken);

        return result.ToHttpResult(onSuccess: upload =>
            TypedResults.Ok(CreateFileContentUploadUrlMapper.ToResponse(upload)));
    }
}
