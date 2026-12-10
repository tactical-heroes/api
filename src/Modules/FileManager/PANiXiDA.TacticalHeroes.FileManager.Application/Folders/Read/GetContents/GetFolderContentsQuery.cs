namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record GetFolderContentsQuery(
    Guid? FolderId,
    PaginationParameters PaginationParameters,
    SortingParameters SortingParameters)
    : IQuery<Result<GetFolderContentsReadModel>>;
