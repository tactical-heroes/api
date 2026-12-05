using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetRootContents;

public sealed class GetRootFolderContentsQueryValidator : AbstractValidator<GetRootFolderContentsQuery>
{
    public GetRootFolderContentsQueryValidator()
    {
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
