using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

public sealed class GetFileTypesHandler(
    FileManagerActions actions,
    IFoldersReadRepository foldersReadRepository,
    FolderAccessPolicy folderAccessPolicy)
    : IQueryHandler<GetFileTypesQuery, Result<IReadOnlyList<FileTypeReadModel>>>, IRequireAuthorization
{
    private static readonly IReadOnlyList<FileTypeReadModel> s_catalog =
        [.. Enum.GetValues<FileType>().Select(type => FileTypeReadModel.ForType(type))];

    public async Task<Result<IReadOnlyList<FileTypeReadModel>>> HandleAsync(
        GetFileTypesQuery query,
        CancellationToken cancellationToken)
    {
        if (query.FolderId is { } id)
        {
            var folder = await foldersReadRepository.GetDetailsByIdAsync(id, cancellationToken);
            return folder is null
                || !folderAccessPolicy.CanRead(new FoldersFilter(
                    AllowedFileType: folder.AllowedFileType,
                    UserId: folder.UserId))
                ? Result.Failure<IReadOnlyList<FileTypeReadModel>>(Error.NotFound("Folder was not found."))
                : Result.Success(actions.GetCreateOptions(folder.AllowedFileType, folder.UserId));
        }

        var types = query.Operation switch
        {
            FileTypeOperation.Create => actions.GetCreateOptions(),
            FileTypeOperation.Update => actions.GetUpdateOptions(),
            _ => s_catalog
        };

        return Result.Success(types);
    }
}
