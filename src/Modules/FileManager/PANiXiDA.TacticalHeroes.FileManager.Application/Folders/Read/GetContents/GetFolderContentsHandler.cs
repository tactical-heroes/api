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
        IReadOnlyList<FolderBreadcrumbReadModel> breadcrumbs = [];
        FolderContentsFilter filter;
        if (query.Filter.FolderId is { } folderId)
        {
            breadcrumbs = await foldersReadRepository.GetBreadcrumbsAsync(folderId, cancellationToken);
            if (!CanReadPath(breadcrumbs, folderId))
            {
                return Result.Failure<GetFolderContentsReadModel>(Error.NotFound("Folder was not found."));
            }

            var current = breadcrumbs[^1];
            filter = new FolderContentsFilter(
                FolderId: current.Id,
                AllowedFileTypes: [current.AllowedFileType],
                UserId: current.UserId);
        }
        else
        {
            var rootFilter = folderAccessPolicy.GetRootReadFilter();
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

        return Result.Success(new GetFolderContentsReadModel(breadcrumbs, page));
    }

    private bool CanReadPath(IReadOnlyList<FolderBreadcrumbReadModel> breadcrumbs, Guid folderId)
    {
        if (breadcrumbs.Count == 0 || breadcrumbs[^1].Id != folderId)
        {
            return false;
        }

        var current = breadcrumbs[^1];
        Guid? parentId = null;
        foreach (var folder in breadcrumbs)
        {
            if (folder.ParentId != parentId
                || folder.UserId != current.UserId
                || folder.AllowedFileType != current.AllowedFileType)
            {
                return false;
            }

            parentId = folder.Id;
        }

        return folderAccessPolicy.CanRead(new FoldersFilter(
            AllowedFileType: current.AllowedFileType,
            UserId: current.UserId));
    }
}
