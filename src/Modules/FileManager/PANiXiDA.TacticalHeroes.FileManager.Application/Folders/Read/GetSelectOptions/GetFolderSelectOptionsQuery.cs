using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;

public sealed record GetFolderSelectOptionsQuery(FoldersFilter Filter, LimitParameters Limit)
    : IQuery<Result<IReadOnlyList<FolderSelectOptionReadModel>>>;
