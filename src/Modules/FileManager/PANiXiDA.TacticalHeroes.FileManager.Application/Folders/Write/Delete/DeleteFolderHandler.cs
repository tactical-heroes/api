using PANiXiDA.Core.Application.Authentication.Abstractions;
using PANiXiDA.Core.Application.Messaging.EventBus;

using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Services;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders.Events;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Write.Delete;

public sealed class DeleteFolderHandler(
    IFoldersRepository foldersRepository,
    FolderAccessService folderAccessService,
    IEventBus eventBus)
    : ICommandHandler<DeleteFolderCommand, Result>, IRequireAuthorization, IRequireTransaction
{
    public async Task<Result> HandleAsync(DeleteFolderCommand command, CancellationToken cancellationToken)
    {
        var id = FolderId.Create(command.Id);
        if (id.IsFailure)
        {
            return Result.Failure(id.Errors);
        }

        var source = await folderAccessService.GetForDeleteAsync(id.Value, cancellationToken);
        if (source.IsFailure)
        {
            return Result.Failure(source.Errors);
        }

        var folder = source.Value;
        foldersRepository.Delete(folder);
        await eventBus.PublishAsync(new FolderDeleted(folder.Id.Value), cancellationToken);

        return Result.Success();
    }
}
