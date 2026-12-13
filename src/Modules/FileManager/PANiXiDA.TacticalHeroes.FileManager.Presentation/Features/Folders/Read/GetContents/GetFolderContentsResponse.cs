namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record GetFolderContentsResponse(
    IReadOnlyList<FolderBreadcrumbResponse> Breadcrumbs,
    PaginationResult<FolderContentItemResponse> Contents);
