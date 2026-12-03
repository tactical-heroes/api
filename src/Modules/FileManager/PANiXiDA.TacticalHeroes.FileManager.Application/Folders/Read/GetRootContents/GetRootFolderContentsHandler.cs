using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetRootContents;

public sealed class GetRootFolderContentsHandler(
    IFoldersReadRepository foldersReadRepository,
    FolderAccessPolicy folderAccessPolicy,
    ICurrentUser currentUser)
    :
        IQueryHandler<GetRootFolderContentsQuery, Result<PaginationResult<FolderContentItemReadModel>>>,
        IRequireAuthorization
{
    public async Task<Result<PaginationResult<FolderContentItemReadModel>>> HandleAsync(
        GetRootFolderContentsQuery query,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return Result.Failure<PaginationResult<FolderContentItemReadModel>>(
                Error.Unauthorized("A user account is required."));
        }

        var allPersonal = folderAccessPolicy.CanRead(new FoldersFilter(AllowedFileType: FileType.Personal.Name));
        var personal = allPersonal || folderAccessPolicy.CanRead(new FoldersFilter(
            AllowedFileType: FileType.Personal.Name,
            UserId: userId));
        var avatars = folderAccessPolicy.CanRead(new FoldersFilter(AllowedFileType: FileType.Avatar.Name));
        if (!personal && !avatars)
        {
            return Result.Failure<PaginationResult<FolderContentItemReadModel>>(
                Error.Forbidden("Access to folders is denied."));
        }

        var filter = new RootFolderContentsFilter(
            IncludePersonal: personal,
            IncludeAvatars: avatars,
            UserId: allPersonal ? null : userId);
        var page = await foldersReadRepository.GetRootContentsPageAsync(
            filter: filter,
            paginationParameters: query.PaginationParameters,
            sortingParameters: query.SortingParameters,
            cancellationToken: cancellationToken);

        return Result.Success(page);
    }
}
