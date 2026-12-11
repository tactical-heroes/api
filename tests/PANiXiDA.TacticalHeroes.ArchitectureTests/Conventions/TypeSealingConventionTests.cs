using PANiXiDA.Core.Application.Persistence;
using PANiXiDA.Core.Domain.Abstractions;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Conventions;

public sealed class TypeSealingConventionTests
{
    private const string InfrastructureAssemblySuffix = ".Infrastructure";

    private static readonly Type[] s_repositoryInterfaceDefinitions =
    [
        typeof(IReadRepository<>),
        typeof(IRepository<,>)
    ];

    [Fact(DisplayName = "Repository implementations should be sealed when declared")]
    public void RepositoryImplementations_Should_BeSealed_When_Declared()
    {
        var repositoryImplementations = GetTypesFromAssemblies(
            InfrastructureAssemblySuffix,
            type =>
                type is { IsClass: true, IsAbstract: false }
                    && type.GetInterfaces().Any(IsRepositoryInterface));

        AssertTypesAreSealed(
            repositoryImplementations,
            "Repository implementations");
    }

    private static Type[] GetTypesFromAssemblies(
        string assemblySuffix,
        Func<Type, bool> predicate)
    {
        return
        [
            .. ArchitectureDefinition.s_productionAssemblies
                .Where(assembly => assembly.GetName().Name?.EndsWith(
                    assemblySuffix,
                    StringComparison.Ordinal) == true)
                .SelectMany(assembly => assembly.GetTypes())
                .Where(predicate)
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
        ];
    }

    private static bool IsRepositoryInterface(Type interfaceType)
    {
        return interfaceType.IsGenericType
            && s_repositoryInterfaceDefinitions.Contains(
                interfaceType.GetGenericTypeDefinition());
    }

    private static void AssertTypesAreSealed(
        IReadOnlyCollection<Type> types,
        string description)
    {
        var violations = types
            .Where(type => !type.IsSealed)
            .Select(type =>
                $"{type.FullName} must be sealed.")
            .ToArray();

        Assert.NotEmpty(types);
        Assert.True(
            violations.Length == 0,
            $"{description} that are not sealed:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }
}
