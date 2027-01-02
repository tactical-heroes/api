using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.TacticalHeroes.Common.Authentication.Permissions;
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
        return CanAccess(
            type: type,
            userId: userId,
            allPersonal: Permissions.FileManager.PersonalFiles.CreateAll.Code,
            ownPersonal: Permissions.FileManager.PersonalFiles.CreateOwn.Code,
            avatar: Permissions.FileManager.Avatars.Create.Code);
    }

    internal bool CanCreateAtRoot()
    {
        return CanCreate(FileType.Personal, currentUser.UserId) || CanCreate(FileType.Avatar, userId: null);
    }

    internal bool CanUpdateScope(FileType type, Guid? userId)
    {
        return CanAccess(
            type: type,
            userId: userId,
            allPersonal: Permissions.FileManager.PersonalFiles.UpdateAll.Code,
            ownPersonal: Permissions.FileManager.PersonalFiles.UpdateOwn.Code,
            avatar: Permissions.FileManager.Avatars.Update.Code);
    }

    internal bool CanUpdateAnotherType(FileType type)
    {
        return type == FileType.Personal
            ? CanUpdateScope(FileType.Avatar, userId: null)
            : CanUpdateScope(FileType.Personal, currentUser.UserId);
    }

    internal bool CanUpdateAnotherOwner(FileType type)
    {
        return type == FileType.Personal
            && currentUser.IsAuthenticated
            && currentUser.HasPermission(Permissions.FileManager.PersonalFiles.UpdateAll.Code);
    }

    internal bool CanDelete(FileType type, Guid? userId)
    {
        return CanAccess(
            type: type,
            userId: userId,
            allPersonal: Permissions.FileManager.PersonalFiles.DeleteAll.Code,
            ownPersonal: Permissions.FileManager.PersonalFiles.DeleteOwn.Code,
            avatar: Permissions.FileManager.Avatars.Delete.Code);
    }

    private bool CanAccess(FileType type, Guid? userId, string allPersonal, string ownPersonal, string avatar)
    {
        if (!currentUser.IsAuthenticated)
        {
            return false;
        }

        if (type == FileType.Personal)
        {
            return currentUser.HasPermission(allPersonal)
                || (userId is not null && userId == currentUser.UserId && currentUser.HasPermission(ownPersonal));
        }

        return type == FileType.Avatar && currentUser.HasPermission(avatar);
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
