namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

internal sealed record GetFolderContentsResponse(
    IReadOnlyList<FolderBreadcrumbResponse> Breadcrumbs,
    PaginationResult<FolderContentItemResponse> Contents);
