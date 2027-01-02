using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

public sealed class FolderContentsFilterValidator : AbstractValidator<FolderContentsFilter>
{
    public FolderContentsFilterValidator()
    {
        RuleFor(filter => filter.FolderId)
            .MustBeValidDomainValue(FolderId.Create);
    }
}
