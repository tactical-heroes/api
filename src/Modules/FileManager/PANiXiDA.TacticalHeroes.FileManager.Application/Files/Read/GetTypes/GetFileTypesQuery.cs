using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

public sealed record GetFileTypesQuery(FileTypeOperation? Operation = null, Guid? FolderId = null)
    : IQuery<Result<IReadOnlyList<FileTypeReadModel>>>;
