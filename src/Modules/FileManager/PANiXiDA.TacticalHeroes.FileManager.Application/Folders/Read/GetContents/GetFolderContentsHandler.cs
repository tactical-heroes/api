using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsHandler(
    IFoldersReadRepository foldersReadRepository,
    FolderAccessPolicy folderAccessPolicy,
    ICurrentUser currentUser)
    : IQueryHandler<GetFolderContentsQuery, Result<GetFolderContentsReadModel>>, IRequireAuthorization
{
    public Task<Result<GetFolderContentsReadModel>> HandleAsync(
        GetFolderContentsQuery query,
        CancellationToken cancellationToken)
    {
        return query.Filter.FolderId is { } folderId
            ? GetFolderContentsAsync(folderId: folderId, query: query, cancellationToken: cancellationToken)
            : GetRootContentsAsync(query, cancellationToken);
    }

    private async Task<Result<GetFolderContentsReadModel>> GetFolderContentsAsync(
        Guid folderId,
        GetFolderContentsQuery query,
        CancellationToken cancellationToken)
    {
        var details = await foldersReadRepository.GetDetailsByIdAsync(folderId, cancellationToken);
        if (details is null
            || !folderAccessPolicy.CanRead(new FoldersFilter(
                AllowedFileType: details.AllowedFileType,
                UserId: details.UserId)))
        {
            return Result.Failure<GetFolderContentsReadModel>(Error.NotFound("Folder was not found."));
        }

        var page = await foldersReadRepository.GetContentsPageAsync(
            id: details.Id,
            allowedFileType: details.AllowedFileType,
            userId: details.UserId,
            paginationParameters: query.PaginationParameters,
            sortingParameters: query.SortingParameters,
            cancellationToken: cancellationToken);

        var folder = new FolderContextReadModel(
            Id: details.Id,
            Name: details.Name,
            ParentId: details.ParentId,
            ParentName: details.ParentName);

        return Result.Success(new GetFolderContentsReadModel(folder, page));
    }

    private async Task<Result<GetFolderContentsReadModel>> GetRootContentsAsync(
        GetFolderContentsQuery query,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return Result.Failure<GetFolderContentsReadModel>(
                Error.Unauthorized("A user account is required."));
        }

        var personalFilter = new FoldersFilter(AllowedFileType: FileType.Personal.Name);
        var allPersonal = folderAccessPolicy.CanRead(personalFilter);
        var personal = allPersonal || folderAccessPolicy.CanRead(personalFilter with { UserId = userId });
        var avatars = folderAccessPolicy.CanRead(new FoldersFilter(AllowedFileType: FileType.Avatar.Name));
        if (!personal && !avatars)
        {
            return Result.Failure<GetFolderContentsReadModel>(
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

        return Result.Success(new GetFolderContentsReadModel(Folder: null, Contents: page));
    }
}
