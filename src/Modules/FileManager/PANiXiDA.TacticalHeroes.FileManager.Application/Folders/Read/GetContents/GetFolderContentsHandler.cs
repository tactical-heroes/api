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
        var details = await foldersReadRepository.GetDetailsByIdAsync(query.Id, cancellationToken);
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
}
