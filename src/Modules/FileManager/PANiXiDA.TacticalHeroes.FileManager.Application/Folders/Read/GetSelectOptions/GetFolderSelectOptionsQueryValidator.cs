using PANiXiDA.Core.Application.Querying.Limiting;
using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetSelectOptions;

public sealed class GetFolderSelectOptionsQueryValidator : AbstractValidator<GetFolderSelectOptionsQuery>
{
    public GetFolderSelectOptionsQueryValidator()
    {
        RuleFor(query => query.Limit)
            .NotNull()
            .SetValidator(new LimitParametersValidator());

        RuleFor(query => query.Filter)
            .NotNull()
            .SetValidator(new FoldersFilterValidator(minSearchLength: 1));
    }
}
