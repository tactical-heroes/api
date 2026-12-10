using System.Reflection;

using PANiXiDA.Core.Domain.Abstractions;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Domain;

public sealed class RepositoryConventionTests
{
    private const string ApplicationAssemblySuffix = ".Application";

    [Fact(
        DisplayName = "Repository constructor parameters should follow type-based naming when repository is injected")]
    public void ConstructorParameters_Should_FollowTypeBasedNaming_When_RepositoryIsInjected()
    {
        var repositoryParameters = ArchitectureDefinition.s_productionAssemblies
            .Where(assembly => assembly.GetName().Name?.EndsWith(
                ApplicationAssemblySuffix,
                StringComparison.Ordinal) == true)
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type => type
                .GetConstructors(
                    BindingFlags.Instance
                        | BindingFlags.Public
                        | BindingFlags.NonPublic)
                .SelectMany(constructor => constructor
                    .GetParameters()
                    .Where(parameter => GetClosedRepositoryContract(
                        parameter.ParameterType) is not null)
                    .Select(parameter => new ConstructorParameter(
                        type,
                        parameter))))
            .OrderBy(candidate => candidate.DeclaringType.FullName, StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(repositoryParameters);

        var violations = repositoryParameters
            .Select(
                candidate => new
                {
                    candidate.DeclaringType,
                    candidate.Parameter,
                    ExpectedName = GetExpectedParameterName(
                        candidate.Parameter.ParameterType)
                })
            .Where(candidate => !string.Equals(
                candidate.Parameter.Name,
                candidate.ExpectedName,
                StringComparison.Ordinal))
            .Select(candidate =>
                $"{candidate.DeclaringType.FullName} constructor parameter "
                    + $"'{candidate.Parameter.Name}' of type "
                    + $"'{candidate.Parameter.ParameterType.FullName}' must be named "
                    + $"'{candidate.ExpectedName}'.")
            .ToArray();

        Assert.True(
            violations.Length == 0,
            string.Join(Environment.NewLine, violations));
    }

    private static Type? GetClosedRepositoryContract(Type type)
    {
        return type
            .GetInterfaces()
            .Append(type)
            .FirstOrDefault(candidate =>
                candidate.IsGenericType
                    && candidate.GetGenericTypeDefinition()
                        == typeof(IRepository<,>));
    }

    private static string GetExpectedParameterName(Type parameterType)
    {
        var typeName = RemoveGenericArity(parameterType.Name);
        var nameWithoutInterfacePrefix = typeName[1..];

        return char.ToLowerInvariant(nameWithoutInterfacePrefix[0])
            + nameWithoutInterfacePrefix[1..];
    }

    private static string RemoveGenericArity(string typeName)
    {
        var genericAritySeparatorIndex =
            typeName.IndexOf('`', StringComparison.Ordinal);

        return genericAritySeparatorIndex < 0
            ? typeName
            : typeName[..genericAritySeparatorIndex];
    }

    private sealed record ConstructorParameter(
        Type DeclaringType,
        ParameterInfo Parameter);
}
