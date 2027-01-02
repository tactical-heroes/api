using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record GetFolderContentsReadModel(
    IReadOnlyList<FolderBreadcrumbReadModel> Breadcrumbs,
    PaginationResult<WithActions<FolderContentItemReadModel>> Contents,
    IReadOnlyList<FileManagerAction> Actions) : IReadModel;
