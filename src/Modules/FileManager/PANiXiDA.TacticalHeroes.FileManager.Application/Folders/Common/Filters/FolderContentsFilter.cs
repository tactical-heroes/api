namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

public sealed record FolderContentsFilter(Guid? FolderId = null) : IFilter;
