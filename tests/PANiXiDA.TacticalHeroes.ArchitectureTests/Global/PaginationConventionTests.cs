using PANiXiDA.Core.Application.Messaging.Mediator.Contracts;
using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.Application.Querying.Sorting;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

public sealed class PaginationConventionTests
{
    [Theory(DisplayName = "Queries with the parameter type should exist when production assemblies are scanned")]
    [InlineData(typeof(PaginationParameters))]
    [InlineData(typeof(SortingParameters))]
    public void QueriesWithParameter_Should_Exist_When_ProductionAssembliesAreScanned(Type parameterType)
    {
        var queries = ArchitectureDefinition.s_productionAssemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.GetInterfaces().Any(contract =>
                contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IQuery<>)))
            .Where(query => query.GetProperties().Any(property => property.PropertyType == parameterType));

        Assert.NotEmpty(queries);
    }
}
