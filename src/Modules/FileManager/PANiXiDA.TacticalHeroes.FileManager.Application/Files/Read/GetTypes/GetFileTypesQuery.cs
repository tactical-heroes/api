namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

public sealed record GetFileTypesQuery : IQuery<Result<IReadOnlyList<FileTypeReadModel>>>;
