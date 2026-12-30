using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.Common.Authentication.Permissions;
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
        if (!currentUser.IsAuthenticated)
        {
            return false;
        }

        if (folder.AllowedFileType == FileType.Personal)
        {
            return currentUser.HasPermission(Permissions.FileManager.PersonalFiles.CreateAll.Code)
                || (folder.UserId?.Value == currentUser.UserId
                    && currentUser.HasPermission(Permissions.FileManager.PersonalFiles.CreateOwn.Code));
        }

        return folder.AllowedFileType == FileType.Avatar
            && currentUser.HasPermission(Permissions.FileManager.Avatars.Create.Code);
    }

    public bool CanUpdate(Folder folder)
    {
        return CanUpdate(folder.AllowedFileType, folder.UserId);
    }

    public bool CanUpdate(FileType allowedFileType, UserId? userId)
    {
        if (!currentUser.IsAuthenticated)
        {
            return false;
        }

        if (allowedFileType == FileType.Personal)
        {
            return currentUser.HasPermission(Permissions.FileManager.PersonalFiles.UpdateAll.Code)
                || (userId?.Value == currentUser.UserId
                    && currentUser.HasPermission(Permissions.FileManager.PersonalFiles.UpdateOwn.Code));
        }

        return allowedFileType == FileType.Avatar
            && currentUser.HasPermission(Permissions.FileManager.Avatars.Update.Code);
    }

    public bool CanDelete(Folder folder)
    {
        if (!currentUser.IsAuthenticated)
        {
            return false;
        }

        if (folder.AllowedFileType == FileType.Personal)
        {
            return currentUser.HasPermission(Permissions.FileManager.PersonalFiles.DeleteAll.Code)
                || (folder.UserId?.Value == currentUser.UserId
                    && currentUser.HasPermission(Permissions.FileManager.PersonalFiles.DeleteOwn.Code));
        }

        return folder.AllowedFileType == FileType.Avatar
            && currentUser.HasPermission(Permissions.FileManager.Avatars.Delete.Code);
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
