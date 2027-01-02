using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetSelectOptions;

[Mapper]
[UseStaticMapper(typeof(FileTypeCodeMapper))]
internal static partial class GetFolderSelectOptionsMapper
{
    [MapPropertyFromSource(nameof(GetFolderSelectOptionsQuery.Filter))]
    internal static partial GetFolderSelectOptionsQuery ToQuery(
        GetFolderSelectOptionsRequest request,
        LimitParameters limit);

    internal static partial IReadOnlyList<FolderSelectOptionResponse> ToResponse(
        IReadOnlyList<FolderSelectOptionReadModel> options);
}
