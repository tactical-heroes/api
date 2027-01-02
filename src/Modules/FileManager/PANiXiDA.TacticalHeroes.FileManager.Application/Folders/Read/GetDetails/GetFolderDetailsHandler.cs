using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetDetails;

public sealed class GetFolderDetailsHandler(
    IFoldersReadRepository foldersReadRepository,
    FolderAccessPolicy folderAccessPolicy,
    FileManagerActions fileManagerActions)
    : IQueryHandler<GetFolderDetailsQuery, Result<GetFolderDetailsReadModel>>, IRequireAuthorization
{
    public async Task<Result<GetFolderDetailsReadModel>> HandleAsync(
        GetFolderDetailsQuery query,
        CancellationToken cancellationToken)
    {
        var folder = await foldersReadRepository.GetDetailsByIdAsync(query.Id, cancellationToken);

        if (folder is null
            || !folderAccessPolicy.CanRead(new FoldersFilter(
                AllowedFileType: folder.AllowedFileType,
                UserId: folder.UserId)))
        {
            return Result.Failure<GetFolderDetailsReadModel>(Error.NotFound("Folder was not found."));
        }

        var actions = fileManagerActions.ForFolder(
            type: folder.AllowedFileType,
            userId: folder.UserId,
            hasContents: folder.HasContents);

        return Result.Success(new GetFolderDetailsReadModel(folder, actions));
    }
}
