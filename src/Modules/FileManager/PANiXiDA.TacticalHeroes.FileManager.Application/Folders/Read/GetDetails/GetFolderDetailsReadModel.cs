using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;

public sealed record GetFolderDetailsReadModel(
    FolderDetailsReadModel Folder,
    IReadOnlyList<FileManagerAction> Actions) : IReadModel;
