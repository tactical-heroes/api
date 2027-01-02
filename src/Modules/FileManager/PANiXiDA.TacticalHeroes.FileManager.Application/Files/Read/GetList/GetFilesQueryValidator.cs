using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Common.Filters;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetList;

public sealed class GetFilesQueryValidator : AbstractValidator<GetFilesQuery>
{
    private static readonly HashSet<string> s_internalFields = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(FileListItemReadModel.UserId),
        nameof(FileListItemReadModel.HasActiveVersion)
    };

    public GetFilesQueryValidator()
    {
        RuleFor(query => query.Filter)
            .NotNull()
            .SetValidator(new FilesFilterValidator());

        RuleFor(query => query.PaginationParameters)
            .NotNull()
            .SetValidator(new PaginationParametersValidator());

        RuleFor(query => query.SortingParameters)
            .NotNull()
            .SetValidator(new FileListItemReadModelSortingValidator());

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
