using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record FolderContentItemReadModel(
    Guid Id,
    string Name,
    bool IsFolder,
    string Type,
    string? ContentType,
    long? Size) : IReadModel
{
    public string TypeDisplayName => FileType.FromName(name: Type).DisplayName;
}
