using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;

public sealed class GetFolderSelectOptionsHandler(
    IFoldersReadRepository foldersReadRepository,
    FolderAccessPolicy folderAccessPolicy)
    :
        IQueryHandler<GetFolderSelectOptionsQuery, Result<IReadOnlyList<FolderSelectOptionReadModel>>>,
        IRequireAuthorization
{
    public async Task<Result<IReadOnlyList<FolderSelectOptionReadModel>>> HandleAsync(
        GetFolderSelectOptionsQuery query,
        CancellationToken cancellationToken)
    {
        var filter = folderAccessPolicy.ApplyReadRestrictions(query.Filter);
        if (filter.IsFailure)
        {
            return Result.Failure<IReadOnlyList<FolderSelectOptionReadModel>>(filter.Errors);
        }

        IReadOnlyList<FolderSelectOptionReadModel> options = await foldersReadRepository.GetSelectOptionsAsync(
            filter: filter.Value,
            limit: query.Limit,
            cancellationToken: cancellationToken);

        return Result.Success(value: options);
    }
}
