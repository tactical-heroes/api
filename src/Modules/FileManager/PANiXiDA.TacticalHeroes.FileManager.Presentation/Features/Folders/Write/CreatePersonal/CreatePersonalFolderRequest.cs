namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Write.CreatePersonal;

internal sealed record CreatePersonalFolderRequest(
    string Name,
    Guid? ParentId = null);
