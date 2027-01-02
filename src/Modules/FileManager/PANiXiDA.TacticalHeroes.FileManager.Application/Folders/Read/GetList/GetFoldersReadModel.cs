using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;

public sealed record GetFoldersReadModel(
    PaginationResult<WithActions<FolderListItemReadModel>> Page,
    IReadOnlyList<FileManagerAction> Actions) : IReadModel;
