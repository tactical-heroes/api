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
    public async Task<Result<GetFolderContentsReadModel>> HandleAsync(
        GetFolderContentsQuery query,
        CancellationToken cancellationToken)
    {
        FolderContextReadModel? folder = null;
        FolderContentsFilter filter;
        if (query.Filter.FolderId is { } folderId)
        {
            var details = await foldersReadRepository.GetDetailsByIdAsync(folderId, cancellationToken);
            if (details is null
                || !folderAccessPolicy.CanRead(new FoldersFilter(
                    AllowedFileType: details.AllowedFileType,
                    UserId: details.UserId)))
            {
                return Result.Failure<GetFolderContentsReadModel>(Error.NotFound("Folder was not found."));
            }

            folder = new FolderContextReadModel(
                Id: details.Id,
                Name: details.Name,
                ParentId: details.ParentId,
                ParentName: details.ParentName);
            filter = new FolderContentsFilter(details.Id)
            {
                AllowedFileTypes = [details.AllowedFileType],
                UserId = details.UserId
            };
        }
        else
        {
            var rootFilter = GetRootFilter();
            if (rootFilter.IsFailure)
            {
                return Result.Failure<GetFolderContentsReadModel>(rootFilter.Errors);
            }

            filter = rootFilter.Value;
        }

        var page = await foldersReadRepository.GetContentsPageAsync(
            filter: filter,
            paginationParameters: query.PaginationParameters,
            sortingParameters: query.SortingParameters,
            cancellationToken: cancellationToken);

        return Result.Success(new GetFolderContentsReadModel(folder, page));
    }

    private Result<FolderContentsFilter> GetRootFilter()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return Result.Failure<FolderContentsFilter>(Error.Unauthorized("A user account is required."));
        }

        var personalType = FileType.Personal.Name;
        var avatarType = FileType.Avatar.Name;
        var personalFilter = new FoldersFilter(AllowedFileType: personalType);
        var allPersonal = folderAccessPolicy.CanRead(personalFilter);
        var personal = allPersonal || folderAccessPolicy.CanRead(personalFilter with { UserId = userId });

        List<string> allowedFileTypes = [];
        if (personal)
        {
            allowedFileTypes.Add(personalType);
        }

        if (folderAccessPolicy.CanRead(new FoldersFilter(AllowedFileType: avatarType)))
        {
            allowedFileTypes.Add(avatarType);
        }

        if (allowedFileTypes.Count == 0)
        {
            return Result.Failure<FolderContentsFilter>(Error.Forbidden("Access to folders is denied."));
        }

        var filter = new FolderContentsFilter
        {
            AllowedFileTypes = [.. allowedFileTypes],
            UserId = personal && !allPersonal ? userId : null
        };

        return Result.Success(filter);
    }
}
