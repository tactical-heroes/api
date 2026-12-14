using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Mapping;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Sorting;
using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Infrastructure;

public sealed class ReadModelConventionTests
{
    [Theory(DisplayName = "Read model components should match application source paths when declared")]
    [InlineData(typeof(IReadModelMapper<,,>))]
    [InlineData(typeof(IReadModelSorting<>))]
    public async Task ReadModelComponents_Should_MatchApplicationSourcePaths_When_Declared(Type contractType)
    {
        var components = GetReadModelComponents(contractType);
        var sources = await ProductionSourceDocumentDiscovery.GetItemsAsync(GetApplicationModelsAsync);
        var violations = components
            .SelectMany(type => GetComponentLocationViolations(type, contractType, sources))
            .ToArray();

        Assert.NotEmpty(components);
        Assert.True(
            violations.Length == 0,
            $"Read model component location violations:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    private static Type[] GetReadModelComponents(Type contractType)
    {
        return InfrastructurePersistenceConvention
            .GetConcreteInfrastructureTypes(type =>
                InfrastructurePersistenceConvention
                    .GetClosedGenericInterface(
                        type,
                        contractType) is not null);
    }

    private static Type GetReadModel(Type type, Type contractType)
    {
        return InfrastructurePersistenceConvention.GetClosedGenericInterface(type, contractType)!
            .GetGenericArguments()[^1];
    }

    private static async Task<ModelSource[]> GetApplicationModelsAsync(string repositoryRoot, Document document)
    {
        if (document.Project.AssemblyName?.EndsWith(".Application", StringComparison.Ordinal) != true)
        {
            return [];
        }

        var root = await document.GetSyntaxRootAsync();
        var semanticModel = await document.GetSemanticModelAsync();
        var projectDirectory = Path.GetDirectoryName(document.Project.FilePath);
        var sourceDirectory = Path.GetDirectoryName(document.FilePath);
        if (root is null || semanticModel is null || projectDirectory is null || sourceDirectory is null)
        {
            return [];
        }

        var directorySegments = Path.GetRelativePath(projectDirectory, sourceDirectory)
            .Split(Path.DirectorySeparatorChar);

        return
        [
            .. root.DescendantNodes().OfType<TypeDeclarationSyntax>()
                .Select(declaration => semanticModel.GetDeclaredSymbol(declaration))
                .OfType<INamedTypeSymbol>()
                .Where(type => type.AllInterfaces
                    .Any(contract => contract.ToDisplayString() == "PANiXiDA.Core.Application.Querying.IReadModel"))
                .Select(type => new ModelSource(
                    document.Project.AssemblyName, type.ToDisplayString(), directorySegments))
        ];
    }

    private static IEnumerable<string> GetComponentLocationViolations(
        Type component,
        Type contractType,
        ModelSource[] sources)
    {
        var model = GetReadModel(component, contractType);
        var module = InfrastructurePersistenceConvention.GetModule(component);
        var modelSources = sources
            .Where(source => source.Assembly == module.ApplicationAssemblyName && source.Name == model.FullName)
            .ToArray();
        if (model.Assembly.GetName().Name != module.ApplicationAssemblyName || modelSources.Length == 0)
        {
            yield return $"{component.FullName}: read model must be declared in {module.ApplicationAssemblyName}.";
            yield break;
        }

        foreach (var source in modelSources)
        {
            var segments = source.DirectorySegments;
            var slice = segments switch
            {
                [_, "Read", .., var readSlice] => readSlice,
                [_, "Common", "ReadModels", ..] => "Common",
                _ => null
            };
            if (slice is null)
            {
                yield return $"{model.FullName} must reside under <Feature>/Read/<UseCase> "
                    + "or <Feature>/Common/ReadModels in Application.";
                continue;
            }

            var expected = $"{module.InfrastructureAssemblyName}.Persistence.Features.{segments[0]}.Read.{slice}";
            if (component.Namespace != expected)
            {
                yield return $"{component.FullName} must match the Application path of {model.FullName} "
                    + $"in {string.Join('/', segments)}.";
            }
        }
    }

    private sealed record ModelSource(string Assembly, string Name, string[] DirectorySegments);
}
