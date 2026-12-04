using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetRootContents;

public sealed record GetRootFolderContentsQuery(
    PaginationParameters PaginationParameters,
    SortingParameters SortingParameters)
    : IQuery<Result<PaginationResult<FolderContentItemReadModel>>>;
