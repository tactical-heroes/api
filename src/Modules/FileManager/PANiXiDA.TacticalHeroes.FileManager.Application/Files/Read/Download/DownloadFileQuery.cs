namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.Download;

public sealed record DownloadFileQuery(Guid Id) : IQuery<Result<FileDownloadReadModel>>;
