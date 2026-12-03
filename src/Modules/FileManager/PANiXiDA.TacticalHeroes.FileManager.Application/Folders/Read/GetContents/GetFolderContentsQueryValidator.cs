using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;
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

        RuleForEach(query => query.SortingParameters.Fields)
            .ChildRules(FolderContentsSortingRules.ValidateField)
            .When(query => query.SortingParameters?.Fields is not null);
    }
}
