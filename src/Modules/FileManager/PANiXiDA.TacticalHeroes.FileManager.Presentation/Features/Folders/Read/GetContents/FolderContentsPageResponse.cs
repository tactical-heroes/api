namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record FolderContentsPageResponse(
    IReadOnlyList<FolderEntryResponse> Folders,
    IReadOnlyList<FileEntryResponse> Files,
    int PageNumber,
    int PageSize,
    long TotalCount,
    long TotalPages,
    bool HasPreviousPage,
    bool HasNextPage);
