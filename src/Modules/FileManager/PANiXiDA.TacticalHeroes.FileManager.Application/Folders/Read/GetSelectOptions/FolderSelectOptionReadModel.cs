namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;

public sealed record FolderSelectOptionReadModel(Guid Id, string Name, string? ParentName) : IReadModel;
