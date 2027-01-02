using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetList;

public sealed record GetFoldersResponse(
    IReadOnlyList<FolderListItemResponse> Items,
    int PageNumber,
    int PageSize,
    long TotalCount,
    long TotalPages,
    bool HasPreviousPage,
    bool HasNextPage,
    IReadOnlyList<FileManagerAction> Actions,
    IReadOnlyList<FileTypeOptionResponse> TypeOptions);
