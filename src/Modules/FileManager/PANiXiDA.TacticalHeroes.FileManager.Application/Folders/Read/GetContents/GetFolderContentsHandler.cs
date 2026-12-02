using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsHandler(
    IFoldersReadRepository foldersReadRepository,
    FolderAccessPolicy folderAccessPolicy)
    : IQueryHandler<GetFolderContentsQuery, Result<PaginationResult<FolderContentItemReadModel>>>, IRequireAuthorization
{
    public async Task<Result<PaginationResult<FolderContentItemReadModel>>> HandleAsync(
        GetFolderContentsQuery query,
        CancellationToken cancellationToken)
    {
        var folder = await foldersReadRepository.GetDetailsByIdAsync(query.Id, cancellationToken);
        if (folder is null
            || !folderAccessPolicy.CanRead(new FoldersFilter(
                AllowedFileType: folder.AllowedFileType,
                UserId: folder.UserId)))
        {
            return Result.Failure<PaginationResult<FolderContentItemReadModel>>(
                Error.NotFound("Folder was not found."));
        }

        var page = await foldersReadRepository.GetContentsPageAsync(
            id: folder.Id,
            allowedFileType: folder.AllowedFileType,
            userId: folder.UserId,
            paginationParameters: query.PaginationParameters,
            sortingParameters: query.SortingParameters,
            cancellationToken: cancellationToken);

        return Result.Success(page);
    }
}
