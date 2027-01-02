using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetList;

internal sealed record GetFoldersResponse(
    PaginationResult<FolderListItemResponse> Page,
    IReadOnlyList<FileManagerAction> Actions);
