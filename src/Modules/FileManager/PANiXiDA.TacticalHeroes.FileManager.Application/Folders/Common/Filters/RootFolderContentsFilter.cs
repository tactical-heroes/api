namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

public sealed record RootFolderContentsFilter(
    bool IncludePersonal,
    bool IncludeAvatars,
    Guid? UserId) : IFilter;
