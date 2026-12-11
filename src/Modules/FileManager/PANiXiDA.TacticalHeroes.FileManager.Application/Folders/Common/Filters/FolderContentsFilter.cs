namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

public sealed record FolderContentsFilter(Guid? FolderId = null) : IFilter
{
    public string[] AllowedFileTypes { get; init; } = [];
    public Guid? UserId { get; init; }
}
