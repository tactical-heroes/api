using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

using PANiXiDA.Core.Domain.Identifiers;
using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Domain;

public sealed class StronglyTypedIdCreationConventionTests
{
    [Fact(DisplayName = "Strongly typed ids should avoid reflective creation when constructor arguments are supplied")]
    public async Task StronglyTypedIds_Should_AvoidReflectiveCreation_When_ConstructorArgumentsAreSupplied()
    {
        var violations = await ProductionSourceDocumentDiscovery.GetItemsAsync(GetDocumentViolationsAsync);

        Assert.True(
            violations.Length == 0,
            $"Strongly typed IDs must be created through their factories:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    [Theory(DisplayName = "Reflective id creation should detect calls when constructor arguments are supplied")]
    [InlineData("Activator.CreateInstance(typeof(SampleId), args)", true)]
    [InlineData("Activator.CreateInstance(type: typeof(SampleId), args: args)", true)]
    [InlineData("Activator.CreateInstance(typeof(IdAlias), Guid.NewGuid())", true)]
    [InlineData("Activator.CreateInstance(typeof(Guid), args)", false)]
    [InlineData("Activator.CreateInstance(typeof(SampleId))", false)]
    [InlineData("Activator.CreateInstance<SampleId>()", false)]
    public void ReflectiveIdCreation_Should_DetectCalls_When_ConstructorArgumentsAreSupplied(
        string expression,
        bool expected)
    {
        var source = $$"""
                       using System;
                       using PANiXiDA.Core.Domain.Identifiers;
                       using IdAlias = SampleId;

                       public static class Sample
                       {
                           public static object? Create(object?[] args) => {{expression}};
                       }
                       public readonly record struct SampleId(Guid Value) : IStronglyTypedId;
                       """;
        var cancellationToken = TestContext.Current.CancellationToken;
        var tree = CSharpSyntaxTree.ParseText(source, cancellationToken: cancellationToken);
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Append(typeof(IStronglyTypedId).Assembly.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path));
        var compilation = CSharpCompilation.Create(
            assemblyName: "IdCreationProbe",
            syntaxTrees: [tree],
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.DoesNotContain(
            compilation.GetDiagnostics(cancellationToken),
            diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

        var violations = GetViolations(tree.GetRoot(cancellationToken), compilation.GetSemanticModel(tree));

        Assert.Equal(expected, violations.Length > 0);
    }

    private static async Task<string[]> GetDocumentViolationsAsync(string repositoryRoot, Document document)
    {
        var root = await document.GetSyntaxRootAsync();
        var model = await document.GetSemanticModelAsync();

        if (root is null || model is null || document.FilePath is null)
        {
            return [];
        }

        var relativePath = Path.GetRelativePath(repositoryRoot, document.FilePath);
        return [.. GetViolations(root, model).Select(expression =>
            $"{relativePath}:{expression.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: "
                + $"'{expression}' can bypass a strongly typed ID factory.")];
    }

    private static InvocationExpressionSyntax[] GetViolations(SyntaxNode root, SemanticModel model)
    {
        var identifier = model.Compilation.GetTypeByMetadataName(typeof(IStronglyTypedId).FullName!);
        var activator = model.Compilation.GetTypeByMetadataName(typeof(Activator).FullName!);

        if (identifier is null || activator is null)
        {
            return [];
        }

        return [.. root.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Where(expression => model.GetOperation(expression) is IInvocationOperation invocation
                && invocation.TargetMethod.Name == nameof(Activator.CreateInstance)
                && SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, activator)
                && invocation.TargetMethod.Parameters.Any(parameter => parameter.Name == "args")
                && invocation.Arguments.Any(argument => argument.Parameter?.Ordinal == 0
                    && argument.Value is ITypeOfOperation typeOf
                    && IsIdentifier(typeOf.TypeOperand, identifier)))];
    }

    private static bool IsIdentifier(ITypeSymbol? type, INamedTypeSymbol identifier)
    {
        if (type is ITypeParameterSymbol parameter)
        {
            return parameter.ConstraintTypes.Any(constraint => IsIdentifier(constraint, identifier));
        }

        return type is not null
            && (SymbolEqualityComparer.Default.Equals(type, identifier)
                || type.AllInterfaces.Any(candidate => SymbolEqualityComparer.Default.Equals(candidate, identifier)));
    }
}
