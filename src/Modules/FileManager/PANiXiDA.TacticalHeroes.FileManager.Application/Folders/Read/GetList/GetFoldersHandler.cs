using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;

public sealed class GetFoldersHandler(
    IFoldersReadRepository foldersReadRepository,
    FolderAccessPolicy folderAccessPolicy,
    FileManagerActions actions)
    : IQueryHandler<GetFoldersQuery, Result<GetFoldersReadModel>>, IRequireAuthorization
{
    public async Task<Result<GetFoldersReadModel>> HandleAsync(
        GetFoldersQuery query,
        CancellationToken cancellationToken)
    {
        var filter = folderAccessPolicy.ApplyReadRestrictions(query.Filter);
        if (filter.IsFailure)
        {
            return Result.Failure<GetFoldersReadModel>(filter.Errors);
        }

        var folders = await foldersReadRepository.GetPageAsync(
            filter: filter.Value,
            paginationParameters: query.PaginationParameters,
            sortingParameters: query.SortingParameters,
            cancellationToken: cancellationToken);

        return Result.Success(new GetFoldersReadModel(
            Page: folders,
            Actions: actions.CanCreateAt() ? [FileManagerAction.CreateFolder] : []));
    }
}
