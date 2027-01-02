using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDetails;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDetails;

[Mapper]
internal static partial class GetFileDetailsMapper
{
    internal static partial GetFileDetailsQuery ToQuery(Guid id);

    internal static GetFileDetailsResponse ToResponse(FileDetailsReadModel model, FileManagerActions actions)
    {
        var available = actions.ForFile(
            type: model.Type,
            userId: model.UserId,
            status: model.Status,
            contentType: model.ContentType,
            size: model.Size,
            hasActiveVersion: model.HasActiveVersion);
        return ToResponse(model, available);
    }

    [MapperIgnoreSource(nameof(FileDetailsReadModel.UserId))]
    [MapperIgnoreSource(nameof(FileDetailsReadModel.HasActiveVersion))]
    private static partial GetFileDetailsResponse ToResponse(
        FileDetailsReadModel model,
        IReadOnlyList<FileManagerAction> actions);
}
