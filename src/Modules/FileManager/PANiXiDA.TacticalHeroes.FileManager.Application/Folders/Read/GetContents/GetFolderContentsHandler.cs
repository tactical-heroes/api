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
            filter = new FolderContentsFilter(
                FolderId: details.Id,
                AllowedFileTypes: [details.AllowedFileType],
                UserId: details.UserId);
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

        return Result.Success(new GetFolderContentsReadModel(folder, page));
    }
}
