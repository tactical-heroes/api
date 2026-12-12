using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Infrastructure;

public sealed class EntityConfigurationConventionTests
{
    private const string MaximumLengthMemberName = "MaxLength";

    private static readonly string[] s_explicitStoreNamingMethods =
    [
        "HasColumnName",
        "ToTable",
        "ToView"
    ];

    [Fact(DisplayName = "Entity type configurations should avoid store naming calls when declared")]
    public void EntityTypeConfigurations_Should_AvoidStoreNamingCalls_When_Declared()
    {
        var configurations = GetEntityTypeConfigurations();
        var violations = configurations
            .SelectMany(GetExplicitStoreNamingViolations)
            .ToArray();

        Assert.NotEmpty(configurations);
        Assert.True(
            violations.Length == 0,
            $"Entity type configuration explicit naming violations:"
                + $"{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    [Fact(DisplayName = "Entity configuration length limits should qualify domain constants when declared")]
    public void EntityConfigurationLengthLimits_Should_QualifyDomainConstants_When_Declared()
    {
        var configurations = GetEntityTypeConfigurations();
        var domainTypesWithMaximumLength = GetDomainTypesWithMaximumLength();
        var violations = configurations
            .SelectMany(configuration =>
                GetLengthConstraintViolations(
                    configuration,
                    domainTypesWithMaximumLength))
            .ToArray();

        Assert.NotEmpty(configurations);
        Assert.NotEmpty(domainTypesWithMaximumLength);
        Assert.True(
            violations.Length == 0,
            $"Entity configuration length limits must qualify a domain "
                + $"type's {MaximumLengthMemberName} constant:"
                + $"{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    private static Type[] GetEntityTypeConfigurations()
    {
        return InfrastructurePersistenceConvention
            .GetConcreteInfrastructureTypes(type =>
                InfrastructurePersistenceConvention
                    .GetClosedGenericInterface(
                        type,
                        typeof(IEntityTypeConfiguration<>)) is not null);
    }

    private static HashSet<string> GetDomainTypesWithMaximumLength()
    {
        var productionAssemblies = ArchitectureDefinition
            .s_productionAssemblies
            .ToDictionary(
                assembly => assembly.GetName().Name
                    ?? throw new InvalidOperationException(
                        $"Could not determine the name of assembly "
                            + $"'{assembly.FullName}'."),
                StringComparer.Ordinal);

        return ArchitectureDefinition.s_modules
            .SelectMany(module => productionAssemblies[
                module.DomainAssemblyName]
                .GetTypes())
            .Where(
                type => type.GetField(MaximumLengthMemberName) is
                {
                    IsLiteral: true,
                    IsStatic: true,
                    IsPublic: true
                })
            .Select(type => type.Name)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static IEnumerable<string> GetLengthConstraintViolations(
        Type configuration,
        IReadOnlySet<string> domainTypesWithMaximumLength)
    {
        return InfrastructurePersistenceConvention
            .FindSourceFiles(configuration)
            .SelectMany(sourceFile =>
            {
                var syntaxRoot = CSharpSyntaxTree
                    .ParseText(File.ReadAllText(sourceFile))
                    .GetRoot();

                return syntaxRoot
                    .DescendantNodes()
                    .OfType<TypeDeclarationSyntax>()
                    .Where(declaration => string.Equals(
                        declaration.Identifier.ValueText,
                        configuration.Name,
                        StringComparison.Ordinal))
                    .SelectMany(declaration => declaration
                        .DescendantNodes()
                        .OfType<InvocationExpressionSyntax>())
                    .Where(invocation => string.Equals(
                        GetInvokedMethodName(invocation),
                        "HasMaxLength",
                        StringComparison.Ordinal))
                    .Where(invocation => !IsDomainMaximumLengthReference(
                        invocation,
                        domainTypesWithMaximumLength))
                    .Select(invocation =>
                        $"{configuration.FullName} calls HasMaxLength "
                            + $"without a qualified domain {MaximumLengthMemberName} "
                            + $"constant at '{Path.GetFileName(sourceFile)}:"
                            + $"{invocation.GetLocation()
                                .GetLineSpan()
                                .StartLinePosition.Line
                                + 1}'.");
            });
    }

    private static bool IsDomainMaximumLengthReference(
        InvocationExpressionSyntax invocation,
        IReadOnlySet<string> domainTypesWithMaximumLength)
    {
        if (invocation.ArgumentList.Arguments.SingleOrDefault()?.Expression is not
            MemberAccessExpressionSyntax
            {
                Name.Identifier.ValueText: MaximumLengthMemberName
            } memberAccess)
        {
            return false;
        }

        var ownerName = memberAccess.Expression
            .DescendantNodesAndSelf()
            .OfType<SimpleNameSyntax>()
            .LastOrDefault()
            ?.Identifier
            .ValueText;

        return ownerName is not null
            && domainTypesWithMaximumLength.Contains(ownerName);
    }

    private static IEnumerable<string> GetExplicitStoreNamingViolations(
        Type configuration)
    {
        return InfrastructurePersistenceConvention
            .FindSourceFiles(configuration)
            .SelectMany(sourceFile =>
            {
                var syntaxRoot = CSharpSyntaxTree
                    .ParseText(File.ReadAllText(sourceFile))
                    .GetRoot();

                return syntaxRoot
                    .DescendantNodes()
                    .OfType<TypeDeclarationSyntax>()
                    .Where(declaration => string.Equals(
                        declaration.Identifier.ValueText,
                        configuration.Name,
                        StringComparison.Ordinal))
                    .SelectMany(declaration => declaration
                        .DescendantNodes()
                        .OfType<InvocationExpressionSyntax>())
                    .Select(
                        invocation => new
                        {
                            Invocation = invocation,
                            MethodName = GetInvokedMethodName(invocation)
                        })
                    .Where(candidate =>
                        candidate.MethodName is not null
                            && s_explicitStoreNamingMethods.Contains(
                                candidate.MethodName,
                                StringComparer.Ordinal))
                    .Select(candidate =>
                        $"{configuration.FullName} explicitly calls "
                            + $"'{candidate.MethodName}' at "
                            + $"'{Path.GetFileName(sourceFile)}:"
                            + $"{candidate.Invocation.GetLocation()
                                .GetLineSpan()
                                .StartLinePosition.Line
                                + 1}'.");
            });
    }

    private static string? GetInvokedMethodName(
        InvocationExpressionSyntax invocation)
    {
        return invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess =>
                memberAccess.Name.Identifier.ValueText,
            IdentifierNameSyntax identifier =>
                identifier.Identifier.ValueText,
            GenericNameSyntax genericName =>
                genericName.Identifier.ValueText,
            _ => null
        };
    }
}
