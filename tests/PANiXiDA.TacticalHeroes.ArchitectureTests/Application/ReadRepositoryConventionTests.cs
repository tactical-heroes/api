using System.Reflection;

using PANiXiDA.Core.Application.Persistence;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Application;

public sealed class ReadRepositoryConventionTests
{
    private const string ApplicationAssemblySuffix = ".Application";

    [Fact(DisplayName = "Read repositories should belong to Application when declared")]
    public void ReadRepositories_Should_BelongToApplication_When_Declared()
    {
        var readRepositories = GetReadRepositories();
        var violations = readRepositories
            .Where(repository => repository.Assembly.GetName().Name?.EndsWith(
                ApplicationAssemblySuffix, StringComparison.Ordinal) != true)
            .Select(repository => $"{repository.FullName} inherits IReadRepository<> "
                + "and must be declared in Application.")
            .ToArray();

        Assert.NotEmpty(readRepositories);
        Assert.True(
            violations.Length == 0,
            $"Read repository location violations:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    [Fact(DisplayName = "Read repository methods should return read models when returned by reference")]
    public void ReadRepositoryMethods_Should_ReturnReadModels_When_ReturnedByReference()
    {
        var violations = GetReadRepositories()
            .SelectMany(repository => repository.GetMethods(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .Where(method => method.ReturnType.IsByRef && !ReadSideConvention.IsReadModelResult(method.ReturnType))
            .Select(method => $"{method.DeclaringType?.FullName}.{method.Name} must return a read model by reference.")
            .ToArray();

        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }

    private static Type[] GetReadRepositories()
    {
        return
        [
            .. ArchitectureDefinition.s_productionAssemblies
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type.IsInterface
                    && type.GetInterfaces().Any(contract =>
                        contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IReadRepository<>)))
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
        ];
    }
}
