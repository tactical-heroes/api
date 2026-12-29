using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetSelectOptions;

[Mapper]
internal static partial class GetFolderSelectOptionsMapper
{
    [MapPropertyFromSource(nameof(GetFolderSelectOptionsQuery.Filter))]
    internal static partial GetFolderSelectOptionsQuery ToQuery(
        GetFolderSelectOptionsRequest request,
        LimitParameters limit);

    internal static partial IReadOnlyList<FolderSelectOptionResponse> ToResponse(
        IReadOnlyList<FolderSelectOptionReadModel> options);

    private static FolderSelectOptionResponse ToResponse(FolderSelectOptionReadModel option) =>
        new(option.Id, option.ParentName is null ? option.Name : $"{option.ParentName} / {option.Name}");
}
