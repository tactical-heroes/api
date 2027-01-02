using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

internal sealed record GetFolderContentsResponse(
    IReadOnlyList<FolderBreadcrumbResponse> Breadcrumbs,
    PaginationResult<FolderContentItemResponse> Contents,
    IReadOnlyList<FileManagerAction> Actions);
