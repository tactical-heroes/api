using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record GetFolderContentsReadModel(
    FolderDetailsReadModel Folder,
    PaginationResult<FolderContentItemReadModel> Contents) : IReadModel;
