using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetList;

public sealed record GetFilesReadModel(PaginationResult<WithActions<FileListItemReadModel>> Page) : IReadModel;
