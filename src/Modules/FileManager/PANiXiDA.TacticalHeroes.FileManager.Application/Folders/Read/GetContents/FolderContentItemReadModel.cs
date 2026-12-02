namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record FolderContentItemReadModel : IReadModel
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Kind { get; init; }
    public required string Type { get; init; }
    public string? Status { get; init; }
    public string? ContentType { get; init; }
    public long? Size { get; init; }
}
