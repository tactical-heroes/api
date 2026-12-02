namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record GetFolderContentsResponse(
    FolderContextResponse Folder,
    FolderContentsPageResponse Contents);

public sealed record FolderContextResponse(
    Guid Id,
    string Name,
    string AllowedFileType,
    Guid? UserId,
    Guid? ParentId,
    string? ParentName);

public sealed record FolderContentsPageResponse(
    IReadOnlyList<FolderEntryResponse> Folders,
    IReadOnlyList<FileEntryResponse> Files,
    int PageNumber,
    int PageSize,
    long TotalCount,
    long TotalPages,
    bool HasPreviousPage,
    bool HasNextPage);

public sealed record FolderEntryResponse(Guid Id, string Name);

public sealed record FileEntryResponse(
    Guid Id,
    string Name,
    string? Status,
    string? ContentType,
    long? Size);
