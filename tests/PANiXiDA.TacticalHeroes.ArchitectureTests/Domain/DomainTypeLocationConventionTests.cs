using PANiXiDA.Core.Domain.AggregateRoots;
using PANiXiDA.Core.Domain.Entities;
using PANiXiDA.Core.Domain.Identifiers;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Domain;

public sealed class DomainTypeLocationConventionTests
{
    private const string DomainAssemblySuffix = ".Domain";
    private const string SourceDirectoryName = "src";

    [Fact(DisplayName = "Aggregate roots should have singular names and plural directories when declared")]
    public void AggregateRoots_Should_HaveSingularNamesAndPluralDirectories_When_Declared()
    {
        var repositoryRoot = FindRepositoryRoot();
        var aggregateRoots = GetDomainTypes()
            .Where(type =>
                type is { IsClass: true, IsAbstract: false }
                    && typeof(IAggregateRoot).IsAssignableFrom(type))
            .ToArray();
        var violations = aggregateRoots
            .SelectMany(type =>
            {
                var assemblyName = GetAssemblyName(type);
                var expectedNamespace =
                    $"{assemblyName}."
                        + $"{EnglishNamingConvention.Pluralize(type.Name)}";

                return GetLocationViolations(
                    repositoryRoot,
                    type,
                    expectedNamespace,
                    $"Aggregate root '{type.FullName}' must have a singular "
                        + $"type name and reside in plural directory "
                        + $"'{EnglishNamingConvention.Pluralize(type.Name)}'.");
            })
            .ToArray();

        Assert.NotEmpty(aggregateRoots);
        Assert.True(
            violations.Length == 0,
            $"Aggregate root location violations:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    [Fact(DisplayName = "Strongly typed ids should match owner names and locations when declared")]
    public void StronglyTypedIds_Should_MatchOwnerNamesAndLocations_When_Declared()
    {
        var repositoryRoot = FindRepositoryRoot();
        var owners = GetDomainOwners();
        var stronglyTypedIds = GetDomainTypes()
            .Where(type =>
                !type.IsInterface
                    && typeof(IStronglyTypedId).IsAssignableFrom(type))
            .ToArray();
        var ownerIdentifiers = owners
            .Select(
                owner => new
                {
                    Owner = owner,
                    Identifier = GetIdentifierType(owner)
                })
            .ToArray();
        var violations = ownerIdentifiers
            .SelectMany(target => GetIdentifierViolations(
                repositoryRoot,
                target.Owner,
                target.Identifier))
            .Concat(stronglyTypedIds
                .Where(identifier => !ownerIdentifiers.Any(target =>
                    target.Identifier == identifier))
                .SelectMany(identifier => GetExternalIdentifierViolations(
                    repositoryRoot,
                    identifier,
                    owners)))
            .ToArray();

        Assert.NotEmpty(owners);
        Assert.NotEmpty(stronglyTypedIds);
        Assert.True(
            violations.Length == 0,
            $"Strongly typed id convention violations:"
                + $"{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    private static Type[] GetDomainTypes()
    {
        return
        [
            .. ArchitectureDefinition.s_productionAssemblies
                .Where(assembly => assembly.GetName().Name?.EndsWith(
                    DomainAssemblySuffix,
                    StringComparison.Ordinal) == true)
                .SelectMany(assembly => assembly.GetTypes())
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
        ];
    }

    private static Type[] GetDomainOwners()
    {
        return
        [
            .. GetDomainTypes()
                .Where(type =>
                    type is { IsClass: true, IsAbstract: false }
                        && typeof(IEntity).IsAssignableFrom(type))
        ];
    }

    private static List<string> GetLocationViolations(
        string repositoryRoot,
        Type type,
        string expectedNamespace,
        string namespaceViolation)
    {
        var violations = new List<string>();

        if (!string.Equals(
            type.Namespace,
            expectedNamespace,
            StringComparison.Ordinal))
        {
            violations.Add(
                $"{namespaceViolation} Expected namespace "
                    + $"'{expectedNamespace}', found '{type.Namespace}'.");
        }

        violations.AddRange(GetSourceFileViolations(
            repositoryRoot,
            type,
            expectedNamespace));

        return violations;
    }

    private static List<string> GetIdentifierViolations(
        string repositoryRoot,
        Type owner,
        Type identifier)
    {
        var expectedIdentifierName = owner.Name + "Id";
        var violations = new List<string>();

        if (!string.Equals(
            identifier.Name,
            expectedIdentifierName,
            StringComparison.Ordinal))
        {
            violations.Add(
                $"{owner.FullName} identifier must be named "
                    + $"'{expectedIdentifierName}', found '{identifier.Name}'.");
        }

        if (!typeof(IStronglyTypedId).IsAssignableFrom(identifier))
        {
            violations.Add(
                $"{owner.FullName} identifier '{identifier.FullName}' must "
                    + $"implement IStronglyTypedId.");
        }

        if (!string.Equals(
            identifier.Namespace,
            owner.Namespace,
            StringComparison.Ordinal))
        {
            violations.Add(
                $"{identifier.FullName} must reside next to its owner "
                    + $"'{owner.FullName}' in namespace '{owner.Namespace}'.");
        }

        violations.AddRange(GetSourceFileViolations(
            repositoryRoot,
            identifier,
            owner.Namespace
                ?? throw new InvalidOperationException(
                    $"Domain owner '{owner.FullName}' has no namespace.")));

        return violations;
    }

    private static List<string> GetExternalIdentifierViolations(
        string repositoryRoot,
        Type identifier,
        IReadOnlyCollection<Type> owners)
    {
        var externalOwner = owners.FirstOrDefault(owner =>
            owner.Assembly != identifier.Assembly
                && owner.Name + "Id" == identifier.Name);
        if (externalOwner is null)
        {
            return
            [
                $"{identifier.FullName} must identify a local aggregate root or "
                    + $"entity, or reference an owner from another module."
            ];
        }

        var expectedNamespace =
            $"{GetAssemblyName(identifier)}.{EnglishNamingConvention.Pluralize(externalOwner.Name)}";
        var violations = GetLocationViolations(
            repositoryRoot,
            identifier,
            expectedNamespace,
            $"External identifier '{identifier.FullName}' must reside in its owner's plural directory.");
        var isReferenced = owners.Any(owner =>
            owner.Assembly == identifier.Assembly
                && (owner.GetProperties().Any(property =>
                    (Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType) == identifier)
                    || owner.GetMethods()
                        .Any(method => method.GetParameters().Any(parameter =>
                            parameter.ParameterType == identifier))));
        if (!isReferenced)
        {
            violations.Add(
                $"{identifier.FullName} must be referenced by aggregate state or method parameters in its module.");
        }

        return violations;
    }

    private static IEnumerable<string> GetSourceFileViolations(
        string repositoryRoot,
        Type type,
        string expectedNamespace)
    {
        var expectedPath = GetExpectedSourceFilePath(
            repositoryRoot,
            type,
            expectedNamespace);

        return File.Exists(expectedPath)
            ? []
            :
            [
                $"{type.FullName} must be declared at "
                    + $"'{Path.GetRelativePath(repositoryRoot, expectedPath)}'."
            ];
    }

    private static string GetExpectedSourceFilePath(
        string repositoryRoot,
        Type type,
        string expectedNamespace)
    {
        var assemblyName = GetAssemblyName(type);
        var module = ArchitectureDefinition.s_modules.Single(candidate =>
            candidate.DomainAssemblyName == assemblyName);
        var moduleDirectoryName =
            module.Name[(module.Name.LastIndexOf('.') + 1)..];
        var namespacePrefix = assemblyName + ".";
        var relativeNamespace = expectedNamespace.StartsWith(
            namespacePrefix,
            StringComparison.Ordinal)
            ? expectedNamespace[namespacePrefix.Length..]
            : throw new InvalidOperationException(
                $"Expected namespace '{expectedNamespace}' must start with "
                    + $"'{namespacePrefix}'.");

        return Path.Combine(
            repositoryRoot,
            SourceDirectoryName,
            ArchitectureDefinition.ModulesDirectoryName,
            moduleDirectoryName,
            assemblyName,
            relativeNamespace.Replace(
                '.',
                Path.DirectorySeparatorChar),
            $"{type.Name.Split('`')[0]}.cs");
    }

    private static Type GetIdentifierType(Type owner)
    {
        for (var currentType = owner;
             currentType is not null;
             currentType = currentType.BaseType)
        {
            if (!currentType.IsGenericType)
            {
                continue;
            }

            var genericTypeDefinition =
                currentType.GetGenericTypeDefinition();

            if (genericTypeDefinition == typeof(AggregateRoot<>)
                || genericTypeDefinition == typeof(Entity<>))
            {
                return currentType.GetGenericArguments()[0];
            }
        }

        throw new InvalidOperationException(
            $"Could not determine identifier type for '{owner.FullName}'.");
    }

    private static string GetAssemblyName(Type type)
    {
        return type.Assembly.GetName().Name
            ?? throw new InvalidOperationException(
                $"Could not determine assembly for '{type.FullName}'.");
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(
                directory.FullName,
                SourceDirectoryName)))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            $"Could not find repository root containing "
                + $"the '{SourceDirectoryName}' directory.");
    }
}
