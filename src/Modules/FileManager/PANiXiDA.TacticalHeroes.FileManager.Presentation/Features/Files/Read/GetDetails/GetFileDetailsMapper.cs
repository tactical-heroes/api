using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDetails;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetDetails;

[Mapper]
internal static partial class GetFileDetailsMapper
{
    internal static partial GetFileDetailsQuery ToQuery(Guid id);

    internal static GetFileDetailsResponse ToResponse(GetFileDetailsReadModel model)
    {
        return ToResponse(model.File, model.Actions);
    }

    [MapperIgnoreSource(nameof(FileDetailsReadModel.UserId))]
    [MapperIgnoreSource(nameof(FileDetailsReadModel.VersionId))]
    private static partial GetFileDetailsResponse ToResponse(
        FileDetailsReadModel model,
        IReadOnlyList<FileManagerAction> actions);
}
