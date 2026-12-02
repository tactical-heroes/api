using PANiXiDA.TacticalHeroes.FileManager.Domain.Folders;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsQueryValidator : AbstractValidator<GetFolderContentsQuery>
{
    public GetFolderContentsQueryValidator()
    {
        RuleFor(query => query.Id)
            .MustBeValidDomainValue(FolderId.Create);

        RuleFor(query => query.PaginationParameters)
            .NotNull()
            .SetValidator(new PaginationParametersValidator());

        RuleFor(query => query.SortingParameters)
            .NotNull()
            .SetValidator(new FolderContentItemReadModelSortingValidator());
    }
}
