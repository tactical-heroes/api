using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;

public sealed record FolderListItemReadModel(
    Guid Id,
    string Name,
    FileType AllowedFileType,
    Guid? ParentId,
    string? ParentName) : IReadModel;
