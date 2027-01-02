using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetDetails;

[Mapper]
internal static partial class GetFolderDetailsMapper
{
    internal static partial GetFolderDetailsQuery ToQuery(Guid id);

    internal static GetFolderDetailsResponse ToResponse(FolderDetailsReadModel model, FileManagerActions actions)
    {
        var available = actions.ForFolder(
            type: model.AllowedFileType,
            userId: model.UserId,
            hasContents: model.HasContents);
        return ToResponse(model, available);
    }

    [MapperIgnoreSource(nameof(FolderDetailsReadModel.HasContents))]
    private static partial GetFolderDetailsResponse ToResponse(
        FolderDetailsReadModel model,
        IReadOnlyList<FileManagerAction> actions);
}
