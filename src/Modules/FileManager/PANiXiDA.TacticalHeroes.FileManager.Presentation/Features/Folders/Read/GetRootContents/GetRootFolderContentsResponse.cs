using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Common.Responses;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetRootContents;

public sealed record GetRootFolderContentsResponse(
    FolderContextResponse? Folder,
    PaginationResult<FolderContentItemResponse> Contents);
