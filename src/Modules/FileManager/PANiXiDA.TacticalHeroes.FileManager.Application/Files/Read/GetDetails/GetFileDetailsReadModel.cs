using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetDetails;

public sealed record GetFileDetailsReadModel(
    FileDetailsReadModel File,
    IReadOnlyList<FileManagerAction> Actions) : IReadModel;
