using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.Core.Domain.Abstractions;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Infrastructure;

public sealed class RepositoryImplementationConventionTests
{
    [Fact(DisplayName = "Repository interfaces should have exactly one implementation when declared")]
    public void RepositoryInterfaces_Should_HaveExactlyOneImplementation_When_Declared()
    {
        var repositoryContracts = GetRepositoryContracts();
        var violations = repositoryContracts
            .Where(contract => contract.Implementations.Length != 1)
            .Select(contract =>
                $"{contract.Interface.FullName} must have exactly one "
                    + $"concrete Infrastructure implementation, found: "
                    + $"{FormatTypes(contract.Implementations)}.")
            .ToArray();

        Assert.NotEmpty(repositoryContracts);
        Assert.True(
            violations.Length == 0,
            $"Repository implementation count violations:"
                + $"{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    private static RepositoryContract[] GetRepositoryContracts()
    {
        return
        [
            .. ArchitectureDefinition.s_modules
                .SelectMany(module =>
                {
                    var domainAssembly =
                        ArchitectureDefinition.s_productionAssemblies.Single(
                            assembly => string.Equals(
                                assembly.GetName().Name,
                                module.DomainAssemblyName,
                                StringComparison.Ordinal));
                    var applicationAssembly =
                        ArchitectureDefinition.s_productionAssemblies.Single(
                            assembly => string.Equals(
                                assembly.GetName().Name,
                                module.ApplicationAssemblyName,
                                StringComparison.Ordinal));
                    var infrastructureAssembly =
                        ArchitectureDefinition.s_productionAssemblies.Single(
                            assembly => string.Equals(
                                assembly.GetName().Name,
                                module.InfrastructureAssemblyName,
                                StringComparison.Ordinal));
                    var implementationTypes = infrastructureAssembly
                        .GetTypes()
                        .Where(type =>
                            type is
                            {
                                IsClass: true,
                                IsAbstract: false
                            })
                        .ToArray();
                    var repositoryInterfaces = domainAssembly
                        .GetTypes()
                        .Where(type =>
                            type.IsInterface
                                && InfrastructurePersistenceConvention
                                    .GetClosedGenericInterface(
                                        type,
                                        typeof(IRepository<,>)) is not null)
                        .Concat(applicationAssembly
                            .GetTypes()
                            .Where(type =>
                                type.IsInterface
                                    && InfrastructurePersistenceConvention
                                        .GetClosedGenericInterface(
                                            type,
                                            typeof(IReadRepository<>)) is not null));

                    return repositoryInterfaces.Select(
                        repositoryInterface => new RepositoryContract(
                            Interface: repositoryInterface,
                            Implementations:
                            [
                                .. implementationTypes.Where(
                                    repositoryInterface.IsAssignableFrom)
                            ]));
                })
                .OrderBy(
                    contract => contract.Interface.FullName,
                    StringComparer.Ordinal)
        ];
    }

    private static string FormatTypes(
        Type[] types)
    {
        return types.Length == 0
            ? "<none>"
            : string.Join(
                ", ",
                types
                    .Select(type => type.FullName)
                    .Order(StringComparer.Ordinal));
    }

    private sealed record RepositoryContract(
        Type Interface,
        Type[] Implementations);
}
