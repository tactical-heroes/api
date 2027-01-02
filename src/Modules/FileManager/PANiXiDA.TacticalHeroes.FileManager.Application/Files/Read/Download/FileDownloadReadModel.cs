namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.Download;

public sealed record FileDownloadReadModel(Stream Content, string FileName, string ContentType) : IReadModel;
