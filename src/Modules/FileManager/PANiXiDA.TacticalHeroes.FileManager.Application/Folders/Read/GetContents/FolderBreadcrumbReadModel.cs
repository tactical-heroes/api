namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record FolderBreadcrumbReadModel(
    Guid Id,
    string Name,
    Guid? ParentId,
    string AllowedFileType,
    Guid? UserId,
    int Depth) : IReadModel;
