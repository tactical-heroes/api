namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record GetFolderContentsReadModel(
    FolderContextReadModel Folder,
    PaginationResult<FolderContentItemReadModel> Contents) : IReadModel;

public sealed record FolderScopeReadModel(
    FolderContextReadModel Folder,
    string AllowedFileType,
    Guid? UserId) : IReadModel;

public sealed record FolderContextReadModel(
    Guid Id,
    string Name,
    Guid? ParentId,
    string? ParentName) : IReadModel;

public sealed record FolderContentItemReadModel : IReadModel
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public bool IsFolder { get; init; }
    public required string Type { get; init; }
    public string? Status { get; init; }
    public string? ContentType { get; init; }
    public long? Size { get; init; }
}
