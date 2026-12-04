using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed record GetFolderContentsReadModel(
    FolderContextReadModel Folder,
    PaginationResult<FolderContentItemReadModel> Contents) : IReadModel;
