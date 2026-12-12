using Microsoft.CodeAnalysis;

using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.Core.Domain.Abstractions;
using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Infrastructure;

public sealed class RepositoryImplementationConventionTests
{
    [Fact(DisplayName = "Repository contracts should be visible to Infrastructure when modules are discovered")]
    public async Task RepositoryContracts_Should_BeVisibleToInfrastructure_When_ModulesAreDiscovered()
    {
        var context = await ProductionSourceDocumentDiscovery.GetContextAsync();
        var modules = ArchitectureDefinition.s_modules;
        var modulesDirectory = Path.Combine(context.RepositoryRoot, "src", ArchitectureDefinition.ModulesDirectoryName);
        var projects = Directory
            .EnumerateFiles(modulesDirectory, "*.Infrastructure.csproj", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension)
            .Order(StringComparer.Ordinal);
        var repositoryContracts = new List<Type>();

        Assert.Empty(ArchitectureDefinition.s_moduleDiscoveryErrors);
        Assert.NotEmpty(modules);
        Assert.Equal(
            modules.Select(module => module.InfrastructureAssemblyName).Order(StringComparer.Ordinal),
            projects);

        foreach (var module in modules)
        {
            var project = Assert.Single(
                context.Solution.Projects,
                candidate => candidate.AssemblyName == module.InfrastructureAssemblyName);
            var compilation = await project.GetCompilationAsync(TestContext.Current.CancellationToken);
            Assert.NotNull(compilation);

            repositoryContracts.AddRange(GetVisibleContracts(
                compilation,
                module.DomainAssemblyName,
                typeof(IRepository<,>)));
            repositoryContracts.AddRange(GetVisibleContracts(
                compilation,
                module.ApplicationAssemblyName,
                typeof(IReadRepository<>)));
        }

        Assert.NotEmpty(repositoryContracts);
    }

    private static IEnumerable<Type> GetVisibleContracts(
        Compilation compilation,
        string assemblyName,
        Type repositoryType)
    {
        var reference = compilation.SourceModule.ReferencedAssemblySymbols
            .SingleOrDefault(assembly => assembly.Name == assemblyName);
        Assert.True(reference is not null, $"{compilation.AssemblyName} must reference {assemblyName}.");

        var layer = ArchitectureDefinition.s_productionAssemblies.Single(
            assembly => assembly.GetName().Name == assemblyName);

        foreach (var contract in layer.GetTypes().Where(type =>
            type.IsInterface
                && InfrastructurePersistenceConvention.GetClosedGenericInterface(type, repositoryType) is not null))
        {
            Assert.NotNull(contract.FullName);
            Assert.True(
                reference.GetTypeByMetadataName(contract.FullName) is not null,
                $"{contract.FullName} must be visible to {compilation.AssemblyName}.");
            yield return contract;
        }
    }
}
