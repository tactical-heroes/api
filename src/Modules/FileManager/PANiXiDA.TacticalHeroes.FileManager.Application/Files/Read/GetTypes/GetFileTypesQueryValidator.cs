namespace PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.GetTypes;

public sealed class GetFileTypesQueryValidator : AbstractValidator<GetFileTypesQuery>
{
    public GetFileTypesQueryValidator()
    {
        RuleFor(query => query.Operation).IsInEnum();
        RuleFor(query => query.FolderId).NotEqual(Guid.Empty);
        RuleFor(query => query.FolderId)
            .Null()
            .When(query => query.Operation != FileTypeOperation.Create)
            .WithMessage("FolderId is only supported for the Create operation.");
    }
}
