using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetList;

public sealed class GetFoldersQueryValidator : AbstractValidator<GetFoldersQuery>
{
    public GetFoldersQueryValidator()
    {
        RuleFor(query => query.Filter)
            .NotNull()
            .SetValidator(new FoldersFilterValidator());

        RuleFor(query => query.PaginationParameters)
            .NotNull()
            .SetValidator(new PaginationParametersValidator());

        RuleFor(query => query.SortingParameters)
            .NotNull()
            .SetValidator(new FolderListItemReadModelSortingValidator());

        RuleForEach(query => query.SortingParameters.Fields)
            .ChildRules(field =>
            {
                field.RuleFor(criterion => criterion.Field)
                    .Must(name => !string.Equals(
                        name,
                        nameof(FolderListItemReadModel.AllowedFileTypeDisplayName),
                        StringComparison.OrdinalIgnoreCase))
                    .WithMessage("Use 'allowedFileType' to sort folders by file type.");
            })
            .When(query => query.SortingParameters?.Fields is not null);
    }
}
