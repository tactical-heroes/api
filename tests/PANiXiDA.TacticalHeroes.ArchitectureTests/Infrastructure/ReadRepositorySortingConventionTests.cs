using System.Reflection;

using PANiXiDA.Core.Application.Querying.Sorting;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Sorting;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Infrastructure;

public sealed class ReadRepositorySortingConventionTests
{
    [Fact(DisplayName = "Read model sorting should be nonempty when default sorting is declared")]
    public void ReadModelSorting_Should_BeNonempty_When_DefaultSortingIsDeclared()
    {
        var sortingTypes = InfrastructurePersistenceConvention.GetConcreteInfrastructureTypes(type =>
            type.GetInterfaces().Any(contract => contract.IsGenericType
                && contract.GetGenericTypeDefinition() == typeof(IReadModelSorting<>)));
        var violations = sortingTypes.Where(type =>
            type.GetProperty(nameof(IReadModelSorting<>.DefaultSorting), BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null) is not SortingParameters { HasSorting: true })
            .Select(type => $"{type.FullName}: DefaultSorting must contain at least one sorting field.")
            .ToArray();

        Assert.NotEmpty(sortingTypes);
        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }
}
