using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Policies;

public sealed class FolderAccessPolicy(ICurrentUser currentUser, FileAccessPolicy fileAccessPolicy)
{
    public bool CanCreate(Folder folder)
    {
        return fileAccessPolicy.CanCreate(folder.AllowedFileType, folder.UserId?.Value);
    }

    public bool CanUpdate(Folder folder)
    {
        return CanUpdate(folder.AllowedFileType, folder.UserId);
    }

    public bool CanUpdate(FileType allowedFileType, UserId? userId)
    {
        return fileAccessPolicy.CanUpdate(allowedFileType, userId);
    }

    public bool CanDelete(Folder folder)
    {
        return fileAccessPolicy.CanDelete(folder.AllowedFileType, folder.UserId?.Value);
    }

    public bool CanRead(FoldersFilter filter)
    {
        return fileAccessPolicy.CanRead(new FilesFilter(Type: filter.AllowedFileType, UserId: filter.UserId));
    }

    public Result<FolderContentsFilter> GetRootReadFilter()
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return Result.Failure<FolderContentsFilter>(Error.Unauthorized("A user account is required."));
        }

        var allowedFileTypes = fileAccessPolicy.GetReadableTypes(userId);
        if (allowedFileTypes.Length == 0)
        {
            return Result.Failure<FolderContentsFilter>(Error.Forbidden("Access to folders is denied."));
        }

        var personalType = Enumerations.FileType.Personal;
        var ownPersonal = allowedFileTypes.Contains(personalType)
            && !CanRead(new FoldersFilter(AllowedFileType: personalType));

        return Result.Success(new FolderContentsFilter(
            AllowedFileTypes: allowedFileTypes,
            UserId: ownPersonal ? userId : null));
    }

    public Result<FoldersFilter> ApplyReadRestrictions(FoldersFilter filter)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return Result.Failure<FoldersFilter>(Error.Unauthorized("A user account is required."));
        }

        if (!CanRead(filter) && filter.UserId is null)
        {
            filter = filter with { UserId = userId };
        }

        return CanRead(filter)
            ? Result.Success(filter)
            : Result.Failure<FoldersFilter>(Error.Forbidden("Access to folders is denied."));
    }
}
