using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsHandler(
    IFoldersReadRepository foldersReadRepository,
    FolderAccessPolicy folderAccessPolicy)
    : IQueryHandler<GetFolderContentsQuery, Result<GetFolderContentsReadModel>>, IRequireAuthorization
{
    public async Task<Result<GetFolderContentsReadModel>> HandleAsync(
        GetFolderContentsQuery query,
        CancellationToken cancellationToken)
    {
        var scope = await foldersReadRepository.GetContentsScopeAsync(query.Id, cancellationToken);
        if (scope is null
            || !folderAccessPolicy.CanRead(new FoldersFilter(
                AllowedFileType: scope.AllowedFileType,
                UserId: scope.UserId)))
        {
            return Result.Failure<GetFolderContentsReadModel>(Error.NotFound("Folder was not found."));
        }

        var page = await foldersReadRepository.GetContentsPageAsync(
            id: scope.Folder.Id,
            allowedFileType: scope.AllowedFileType,
            userId: scope.UserId,
            paginationParameters: query.PaginationParameters,
            sortingParameters: query.SortingParameters,
            cancellationToken: cancellationToken);

        return Result.Success(new GetFolderContentsReadModel(scope.Folder, page));
    }
}
