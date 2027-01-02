using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record GetFolderContentsResponse(
    IReadOnlyList<FolderBreadcrumbResponse> Breadcrumbs,
    PaginationResult<FolderContentItemResponse> Contents,
    IReadOnlyList<FileManagerAction> Actions,
    IReadOnlyList<FileTypeOptionResponse> TypeOptions);
