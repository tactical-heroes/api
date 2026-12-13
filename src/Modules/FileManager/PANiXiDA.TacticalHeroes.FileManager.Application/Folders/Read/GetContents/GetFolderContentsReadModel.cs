namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record GetFolderContentsReadModel(
    IReadOnlyList<FolderBreadcrumbReadModel> Breadcrumbs,
    PaginationResult<FolderContentItemReadModel> Contents) : IReadModel;
