using PANiXiDA.Core.Application.Authentication.Abstractions;

using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.ReadModels;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Policies;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

public sealed class FileManagerActions(ICurrentUser currentUser, FileAccessPolicy accessPolicy)
{
    private static readonly FileType[] s_types = Enum.GetValues<FileType>();

    private IReadOnlyList<FileTypeReadModel>? _updateOptions;

    public bool CanCreateAt(FileType? parentType = null, Guid? parentOwnerId = null)
    {
        return parentType is { } type
            ? accessPolicy.CanCreate(type.ToDomain(), parentOwnerId)
            : s_types.Any(value => accessPolicy.GetCreateOwnerAccess(value.ToDomain()) is not null);
    }

    public IReadOnlyList<FileTypeReadModel> GetCreateOptions(FileType? parentType = null, Guid? parentOwnerId = null)
    {
        if (parentType is not { } type)
        {
            return GetOptions(accessPolicy.GetCreateOwnerAccess);
        }

        return CanCreateAt(type, parentOwnerId)
            ? [FileTypeReadModel.ForType(type, parentOwnerId)]
            : [];
    }

    public IReadOnlyList<FileTypeReadModel> GetUpdateOptions()
    {
        return _updateOptions ??= GetOptions(accessPolicy.GetUpdateOwnerAccess);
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

    private bool HasAlternativeScope(FileType type)
    {
        return GetUpdateOptions().Any(option =>
            option.Type != type || (option.OwnerRequired && option.FixedOwnerId is null));
    }

    private IReadOnlyList<FileTypeReadModel> GetOptions(
        Func<Domain.Common.Enumerations.FileType, FileOwnerAccess?> getOwnerAccess)
    {
        var options = new List<FileTypeReadModel>();
        foreach (var type in s_types)
        {
            if (getOwnerAccess(type.ToDomain()) is { } access)
            {
                options.Add(FileTypeReadModel.ForType(type, access.FixedOwnerId));
            }
        }

        return options;
    }
}
