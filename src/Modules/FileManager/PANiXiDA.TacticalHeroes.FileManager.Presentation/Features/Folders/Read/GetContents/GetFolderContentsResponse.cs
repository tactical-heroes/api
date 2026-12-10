namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record GetFolderContentsResponse(
    FolderContextResponse? Folder,
    PaginationResult<FolderContentItemResponse> Contents);
