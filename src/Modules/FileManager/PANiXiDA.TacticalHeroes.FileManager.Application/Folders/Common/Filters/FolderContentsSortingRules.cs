using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.ReadModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Common.Filters;

internal static class FolderContentsSortingRules
{
    internal static void ValidateField(InlineValidator<SortField> field)
    {
        field.RuleFor(criterion => criterion.Field)
            .Must(name => !string.Equals(
                name,
                nameof(FolderContentItemReadModel.TypeDisplayName),
                StringComparison.OrdinalIgnoreCase))
            .WithMessage("Use 'type' to sort folder contents by type.");
    }
}
