namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Read.GetContents;

public sealed record GetFolderContentsResponse(
    FolderContextResponse Folder,
    PaginationResult<FolderContentItemResponse> Contents);

public sealed record FolderContextResponse(
    Guid Id,
    string Name,
    Guid? ParentId,
    string? ParentName);

public sealed record FolderContentItemResponse(
    Guid Id,
    string Name,
    bool IsFolder,
    string Type,
    string? Status,
    string? ContentType,
    long? Size);
