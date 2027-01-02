using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsHandler(
    IFoldersReadRepository foldersReadRepository,
    FolderAccessPolicy folderAccessPolicy,
    FileManagerActions fileManagerActions)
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

        var parent = breadcrumbs.Count > 0 ? breadcrumbs[^1] : null;

        return Result.Success(new GetFolderContentsReadModel(
            Breadcrumbs: breadcrumbs,
            Contents: WithActions<FolderContentItemReadModel>.FromPage(page, GetItemActions),
            Actions: fileManagerActions.ForFolderContents(parent?.AllowedFileType, parent?.UserId)));
    }

    private IReadOnlyList<FileManagerAction> GetItemActions(FolderContentItemReadModel item)
    {
        return item.Status is { } status
            ? fileManagerActions.ForFile(
                type: item.Type,
                userId: item.UserId,
                status: status,
                contentType: item.ContentType,
                size: item.Size,
                versionId: item.VersionId)
            : fileManagerActions.ForFolder(type: item.Type, userId: item.UserId, hasContents: item.HasContents);
    }

    private bool CanReadPath(IReadOnlyList<FolderBreadcrumbReadModel> breadcrumbs, Guid folderId)
    {
        if (breadcrumbs.Count == 0 || breadcrumbs[^1].Id != folderId)
        {
            return false;
        }

        Guid? parentId = null;
        foreach (var folder in breadcrumbs)
        {
            if (folder.ParentId != parentId)
            {
                return false;
            }

            parentId = folder.Id;
        }

        var current = breadcrumbs[^1];
        return folderAccessPolicy.CanRead(new FoldersFilter(
            AllowedFileType: current.AllowedFileType,
            UserId: current.UserId));
    }
}
