namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetTypes;

public sealed record FileTypeResponse(string Code, string DisplayName, bool OwnerRequired, Guid? FixedOwnerId);
