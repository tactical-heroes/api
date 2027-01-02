using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.GetTypes;

public sealed record GetFileTypesRequest(FileTypeOperation? Operation = null, Guid? FolderId = null);
