namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record FolderContextReadModel(
    Guid Id,
    string Name,
    Guid? ParentId,
    string? ParentName) : IReadModel;
