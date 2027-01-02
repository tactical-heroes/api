using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.TacticalHeroes.Common.Authentication.Permissions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Users;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;
using FileType = PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations.FileType;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;

public sealed class FileAccessPolicy(ICurrentUser currentUser)
{
    public bool CanCreate(File file)
    {
        return CanCreate(file.Type, file.UserId?.Value);
    }

    public bool CanRead(File file)
    {
        return CanRead(file.Type.ToEnum(), file.UserId?.Value);
    }

    public bool CanRead(FilesFilter filter)
    {
        return CanRead(filter.Type, filter.UserId);
    }

    public Enumerations.FileType[] GetReadableTypes(Guid? userId)
    {
        return [.. Enum.GetValues<Enumerations.FileType>().Where(type => CanRead(type, userId))];
    }

    public bool CanUpdate(File file)
    {
        return CanUpdate(file.Type, file.UserId);
    }

    public bool CanUpdate(FileType type, UserId? userId)
    {
        return CanUpdateScope(type, userId?.Value);
    }

    public bool CanDelete(File file)
    {
        return CanDelete(file.Type, file.UserId?.Value);
    }

    public Result<FilesFilter> ApplyReadRestrictions(FilesFilter filter)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return Result.Failure<FilesFilter>(Error.Unauthorized("A user account is required."));
        }

        if (!CanRead(filter) && filter.UserId is null)
        {
            filter = filter with { UserId = userId };
        }

        return CanRead(filter)
            ? Result.Success(filter)
            : Result.Failure<FilesFilter>(Error.Forbidden("Access to files is denied."));
    }

    internal bool CanCreate(FileType type, Guid? userId)
    {
        return AllowsOwner(GetCreateOwnerSelection(type), userId);
    }

    internal FileOwnerSelection? GetCreateOwnerSelection(FileType type)
    {
        return GetOwnerSelection(
            type: type,
            allPersonal: Permissions.FileManager.PersonalFiles.CreateAll.Code,
            ownPersonal: Permissions.FileManager.PersonalFiles.CreateOwn.Code,
            avatar: Permissions.FileManager.Avatars.Create.Code);
    }

    internal bool CanUpdateScope(FileType type, Guid? userId)
    {
        return AllowsOwner(GetUpdateOwnerSelection(type), userId);
    }

    internal FileOwnerSelection? GetUpdateOwnerSelection(FileType type)
    {
        return GetOwnerSelection(
            type: type,
            allPersonal: Permissions.FileManager.PersonalFiles.UpdateAll.Code,
            ownPersonal: Permissions.FileManager.PersonalFiles.UpdateOwn.Code,
            avatar: Permissions.FileManager.Avatars.Update.Code);
    }

    internal bool CanDelete(FileType type, Guid? userId)
    {
        var selection = GetOwnerSelection(
            type: type,
            allPersonal: Permissions.FileManager.PersonalFiles.DeleteAll.Code,
            ownPersonal: Permissions.FileManager.PersonalFiles.DeleteOwn.Code,
            avatar: Permissions.FileManager.Avatars.Delete.Code);

        return AllowsOwner(selection, userId);
    }

    private FileOwnerSelection? GetOwnerSelection(
        FileType type, string allPersonal, string ownPersonal, string avatar)
    {
        if (!currentUser.IsAuthenticated)
        {
            return null;
        }

        if (type == FileType.Personal)
        {
            if (currentUser.HasPermission(allPersonal))
            {
                return FileOwnerSelection.AnyAllowedUser;
            }

            return currentUser.UserId is not null && currentUser.HasPermission(ownPersonal)
                ? FileOwnerSelection.CurrentUser
                : null;
        }

        return type == FileType.Avatar && currentUser.HasPermission(avatar)
            ? FileOwnerSelection.None
            : null;
    }

    private bool AllowsOwner(FileOwnerSelection? selection, Guid? userId)
    {
        return selection switch
        {
            FileOwnerSelection.None => true,
            FileOwnerSelection.CurrentUser => userId is not null && userId == currentUser.UserId,
            FileOwnerSelection.AnyAllowedUser => true,
            _ => false
        };
    }

    private bool CanRead(Enumerations.FileType? type, Guid? userId)
    {
        if (!currentUser.IsAuthenticated)
        {
            return false;
        }

        if (type is null)
        {
            return Enum.GetValues<Enumerations.FileType>().All(value => CanRead(value, userId));
        }

        if (type == Enumerations.FileType.Personal)
        {
            return currentUser.HasPermission(Permissions.FileManager.PersonalFiles.ReadAll.Code)
                || (userId is { } ownerId
                    && ownerId == currentUser.UserId
                    && currentUser.HasPermission(Permissions.FileManager.PersonalFiles.ReadOwn.Code));
        }

        return type == Enumerations.FileType.Avatar
            && currentUser.HasPermission(Permissions.FileManager.Avatars.Read.Code);
    }
}
