namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

public sealed record FileTypeReadModel(string Code, string DisplayName, bool OwnerRequired) : IReadModel;
