using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

public sealed class FileManagerActions(ICurrentUser currentUser, FileAccessPolicy accessPolicy)
{
    private IReadOnlyList<FileTypeOption>? _createOptions;
    private IReadOnlyList<FileTypeOption>? _updateOptions;

    public IReadOnlyList<FileTypeOption> GetCreateOptions(FileType? parentType = null, Guid? parentOwnerId = null)
    {
        if (parentType is not { } type)
        {
            return _createOptions ??= GetOptions(accessPolicy.GetCreateOwnerSelection);
        }

        return accessPolicy.CanCreate(type.ToDomain(), parentOwnerId)
            ? [CreateOption(
                type: type,
                selection: parentOwnerId is null ? FileOwnerSelection.None : FileOwnerSelection.Fixed,
                ownerId: parentOwnerId)]
            : [];
    }

    public IReadOnlyList<FileTypeOption> GetUpdateOptions()
    {
        return _updateOptions ??= GetOptions(accessPolicy.GetUpdateOwnerSelection);
    }

    public IReadOnlyList<FileManagerAction> ForFolder(FileType type, Guid? userId, bool hasContents)
    {
        var actions = new List<FileManagerAction>();
        var domainType = type.ToDomain();

        if (accessPolicy.CanUpdateScope(domainType, userId))
        {
            actions.Add(FileManagerAction.Rename);
            actions.Add(FileManagerAction.Move);

            if (!hasContents && HasAlternativeScope(type))
            {
                actions.Add(FileManagerAction.ChangeTypeOrOwner);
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
        bool hasActiveVersion)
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

            if (File.CanReplaceContent(domainStatus)
                && hasActiveVersion
                && contentType is not null
                && size is { } contentSize
                && FileRelocationPolicy.CanCopy(contentSize)
                && HasAlternativeScope(type))
            {
                actions.Add(FileManagerAction.ChangeTypeOrOwner);
            }

            if (File.CanReplaceContent(domainStatus))
            {
                actions.Add(FileManagerAction.ReplaceContent);
            }
        }

        if (accessPolicy.CanDelete(domainType, userId) && File.CanBeginDeletion(domainStatus))
        {
            actions.Add(FileManagerAction.Delete);
        }

        if (currentUser.UserId is not null
            && File.HasDownloadableStatus(domainStatus)
            && hasActiveVersion
            && contentType is not null
            && accessPolicy.CanRead(new FilesFilter(Type: type, UserId: userId)))
        {
            actions.Add(FileManagerAction.Download);
        }

        return actions;
    }

    private static FileTypeOption CreateOption(FileType type, FileOwnerSelection selection, Guid? ownerId)
    {
        var domainType = type.ToDomain();
        return new FileTypeOption(
            Type: type,
            DisplayName: domainType.DisplayName,
            OwnerRequired: domainType.RequiresOwner,
            OwnerSelection: selection,
            OwnerId: ownerId);
    }

    private bool HasAlternativeScope(FileType type)
    {
        return GetUpdateOptions().Any(option =>
            option.Type != type || option.OwnerSelection == FileOwnerSelection.AnyAllowedUser);
    }

    private IReadOnlyList<FileTypeOption> GetOptions(
        Func<Domain.Common.Enumerations.FileType, FileOwnerSelection?> getOwnerSelection)
    {
        var options = new List<FileTypeOption>();
        foreach (var type in Enum.GetValues<FileType>())
        {
            if (getOwnerSelection(type.ToDomain()) is { } selection)
            {
                var ownerId = selection == FileOwnerSelection.CurrentUser ? currentUser.UserId : null;
                options.Add(CreateOption(type: type, selection: selection, ownerId: ownerId));
            }
        }

        return options;
    }
}
