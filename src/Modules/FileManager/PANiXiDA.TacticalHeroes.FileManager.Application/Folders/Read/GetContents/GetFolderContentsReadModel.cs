namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record GetFolderContentsReadModel(
    FolderContextReadModel Folder,
    PaginationResult<FolderContentItemReadModel> Contents) : IReadModel;

public sealed record FolderContextReadModel(
    Guid Id,
    string Name,
    Guid? ParentId,
    string? ParentName) : IReadModel;

public sealed record FolderContentItemReadModel(
    Guid Id,
    string Name,
    bool IsFolder,
    string Type,
    string? ContentType,
    long? Size) : IReadModel;
