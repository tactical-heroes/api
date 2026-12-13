using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Mapping;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Models;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Sorting;
using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Infrastructure;

public sealed class ReadModelConventionTests
{
    private const string ReadDbModelSuffix = "ReadDbModel";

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

    [Fact(
        DisplayName = "Read database models should have bidirectional navigations when generated with additional properties")]
    public void ReadDatabaseModels_Should_HaveBidirectionalNavigations_When_GeneratedWithAdditionalProperties()
    {
        var readDbModels = GetReadDatabaseModels();
        var violations = readDbModels
            .Where(HasAdditionalProperties)
            .Where(HasOnlyGeneratedDeclarations)
            .SelectMany(readDbModel =>
                GetAggregateNavigationViolations(
                    readDbModel,
                    readDbModels))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"Read database model navigation violations:{Environment.NewLine}"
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

    private static Type[] GetReadDatabaseModels()
    {
        return InfrastructurePersistenceConvention
            .GetConcreteInfrastructureTypes(type =>
                InfrastructurePersistenceConvention
                    .GetClosedGenericBaseType(
                        type,
                        typeof(ReadDbModel<>)) is not null
                    || InfrastructurePersistenceConvention
                        .GetClosedGenericBaseType(
                            type,
                            typeof(AuditableReadDbModel<>)) is not null);
    }

    private static bool HasOnlyGeneratedDeclarations(Type model)
    {
        return model.IsDefined(typeof(System.CodeDom.Compiler.GeneratedCodeAttribute), inherit: false)
            || InfrastructurePersistenceConvention.FindSourceFiles(model).All(IsGeneratedDeclaration);
    }

    private static bool IsGeneratedDeclaration(string path)
    {
        return path.Split(Path.DirectorySeparatorChar).Contains("Generated", StringComparer.OrdinalIgnoreCase)
            || path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".g.i.cs", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase)
            || File.ReadLines(path)
                .TakeWhile(line =>
                    string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                .Any(line => line.Contains("<auto-generated", StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasAdditionalProperties(Type model)
    {
        var properties = model.GetProperties();
        return properties.Any(property =>
            property.GetAccessors()[0].IsStatic || property.GetIndexParameters().Length > 0)
            || properties.GroupBy(property => property.Name).Any(group => group.Count() > 1);
    }

    private static IEnumerable<string> GetAggregateNavigationViolations(
        Type dependentReadDbModel,
        IReadOnlyCollection<Type> readDbModels)
    {
        var module =
            InfrastructurePersistenceConvention.GetModule(dependentReadDbModel);
        var aggregateNames = InfrastructurePersistenceConvention
            .GetAggregateRootTypes(module)
            .Select(type => type.Name)
            .ToHashSet(StringComparer.Ordinal);

        var properties = dependentReadDbModel.GetProperties();
        foreach (var foreignKey in properties.Where(property =>
            property.Name.Length > "Id".Length && property.Name.EndsWith("Id", StringComparison.Ordinal)))
        {
            var aggregateName = foreignKey.Name[..^"Id".Length];

            if (!aggregateNames.Contains(aggregateName))
            {
                continue;
            }

            var principalReadDbModel = readDbModels.SingleOrDefault(type =>
                type.Assembly == dependentReadDbModel.Assembly
                    && string.Equals(
                        type.Name,
                        aggregateName + ReadDbModelSuffix,
                        StringComparison.Ordinal));

            if (principalReadDbModel is null)
            {
                yield return
                    $"{dependentReadDbModel.FullName}.{foreignKey.Name} "
                        + $"references aggregate '{aggregateName}', but its "
                        + $"{ReadDbModelSuffix} is not declared in the module.";
                continue;
            }

            var referenceNavigation = properties
                .SingleOrDefault(property =>
                    property.PropertyType == principalReadDbModel);

            if (referenceNavigation is null)
            {
                yield return
                    $"{dependentReadDbModel.FullName}.{foreignKey.Name} "
                        + $"must have a reference navigation to "
                        + $"{principalReadDbModel.FullName}.";
            }
            else if (new NullabilityInfoContext()
                         .Create(referenceNavigation)
                         .ReadState != NullabilityState.Nullable)
            {
                yield return
                    $"{dependentReadDbModel.FullName}."
                        + $"{referenceNavigation.Name} reference navigation "
                        + $"must be nullable.";
            }

            if (!principalReadDbModel
                .GetProperties()
                .Any(property => IsCollectionOf(
                    property.PropertyType,
                    dependentReadDbModel)))
            {
                yield return
                    $"{principalReadDbModel.FullName} must have a collection "
                        + $"navigation to {dependentReadDbModel.FullName} for "
                        + $"{dependentReadDbModel.FullName}.{foreignKey.Name}.";
            }
        }
    }

    private static bool IsCollectionOf(
        Type propertyType,
        Type elementType)
    {
        return propertyType
            .GetInterfaces()
            .Append(propertyType)
            .Any(type =>
                type.IsGenericType
                    && type.GetGenericTypeDefinition() == typeof(ICollection<>)
                    && type.GenericTypeArguments[0] == elementType);
    }

    private sealed record ModelSource(string Assembly, string Name, string[] DirectorySegments);
}
