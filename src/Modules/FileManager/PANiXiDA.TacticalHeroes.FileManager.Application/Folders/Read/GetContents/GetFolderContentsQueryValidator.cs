using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Read.GetContents;

public sealed class GetFolderContentsQueryValidator : AbstractValidator<GetFolderContentsQuery>
{
    private static readonly HashSet<string> s_internalFields = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(FolderContentItemReadModel.Status),
        nameof(FolderContentItemReadModel.HasActiveVersion),
        nameof(FolderContentItemReadModel.HasContents)
    };

    public GetFolderContentsQueryValidator()
    {
        RuleFor(query => query.Filter)
            .NotNull()
            .SetValidator(new FolderContentsFilterValidator());

        RuleFor(query => query.PaginationParameters)
            .NotNull()
            .SetValidator(new PaginationParametersValidator());

        RuleFor(query => query.SortingParameters)
            .NotNull()
            .SetValidator(new FolderContentItemReadModelSortingValidator());

        RuleForEach(query => query.SortingParameters.Fields)
            .ChildRules(field =>
            {
                field.RuleFor(criterion => criterion.Field)
                    .Must(name => !string.Equals(
                        name,
                        nameof(FolderContentItemReadModel.TypeDisplayName),
                        StringComparison.OrdinalIgnoreCase))
                    .WithMessage("Use 'type' to sort folder contents by type.");
            })
            .When(query => query.SortingParameters?.Fields is not null);

        RuleForEach(query => query.SortingParameters.Fields)
            .ChildRules(field =>
            {
                field.RuleFor(criterion => criterion.Field)
                    .Must(name => !s_internalFields.Contains(name))
                    .WithMessage("The selected field cannot be used for sorting.");
            })
            .When(query => query.SortingParameters?.Fields is not null);
    }
}
