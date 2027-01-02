using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetDetails;

[Mapper]
internal static partial class GetFolderDetailsMapper
{
    internal static partial GetFolderDetailsQuery ToQuery(Guid id);

    internal static GetFolderDetailsResponse ToResponse(GetFolderDetailsReadModel model)
    {
        return ToResponse(model.Folder, model.Actions);
    }

    [MapperIgnoreSource(nameof(FolderDetailsReadModel.HasContents))]
    private static partial GetFolderDetailsResponse ToResponse(
        FolderDetailsReadModel model,
        IReadOnlyList<FileManagerAction> actions);
}
