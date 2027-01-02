using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;

using DomainFileType = PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations.FileType;
using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

public sealed class FileManagerActions(ICurrentUser currentUser, FileAccessPolicy accessPolicy)
{
    public IReadOnlyList<FileManagerAction> ForFolderList()
    {
        return accessPolicy.CanCreateAtRoot() ? [FileManagerAction.CreateFolder] : [];
    }

    public IReadOnlyList<FileManagerAction> ForFolderContents(FileType? parentType, Guid? parentOwnerId)
    {
        var canCreate = parentType is { } type
            ? accessPolicy.CanCreate(type.ToDomain(), parentOwnerId)
            : accessPolicy.CanCreateAtRoot();

        return canCreate ? [FileManagerAction.CreateFolder, FileManagerAction.UploadFile] : [];
    }

    public IReadOnlyList<FileManagerAction> ForFolder(FileType type, Guid? userId, bool hasContents)
    {
        var actions = new List<FileManagerAction>();
        var domainType = type.ToDomain();

        if (accessPolicy.CanUpdateScope(domainType, userId))
        {
            actions.Add(FileManagerAction.Rename);
            actions.Add(FileManagerAction.Move);

            if (!hasContents)
            {
                AddScopeChangeActions(actions, domainType);
            }
        }

        if (accessPolicy.CanDelete(domainType, userId))
        {
            actions.Add(FileManagerAction.Delete);
        }

        return actions;
    }

    public IReadOnlyList<FileManagerAction> ForFile(
        FileType type,
        Guid? userId,
        FileStatus status,
        string? contentType,
        long? size,
        string? versionId)
    {
        var actions = new List<FileManagerAction>();
        var domainType = type.ToDomain();
        var domainStatus = status.ToDomain();

        if (accessPolicy.CanUpdateScope(domainType, userId))
        {
            if (File.CanEditMetadata(domainStatus))
            {
                actions.Add(FileManagerAction.Rename);
                actions.Add(FileManagerAction.Move);
            }

            if (File.CanReplaceContent(domainStatus))
            {
                if (versionId is not null
                    && contentType is not null
                    && size is { } contentSize
                    && FileRelocationPolicy.CanCopy(contentSize))
                {
                    AddScopeChangeActions(actions, domainType);
                }

                actions.Add(FileManagerAction.ReplaceContent);
            }
        }

        if (accessPolicy.CanDelete(domainType, userId) && File.CanBeginDeletion(domainStatus))
        {
            actions.Add(FileManagerAction.Delete);
        }

        if (currentUser.UserId is not null
            && File.HasDownloadableStatus(domainStatus)
            && versionId is not null
            && contentType is not null
            && accessPolicy.CanRead(new FilesFilter(Type: type, UserId: userId)))
        {
            actions.Add(FileManagerAction.Download);
        }

        return actions;
    }

    private void AddScopeChangeActions(List<FileManagerAction> actions, DomainFileType type)
    {
        if (accessPolicy.CanUpdateAnotherType(type))
        {
            actions.Add(FileManagerAction.ChangeType);
        }

        if (accessPolicy.CanUpdateAnotherOwner(type))
        {
            actions.Add(FileManagerAction.ChangeOwner);
        }
    }
}
