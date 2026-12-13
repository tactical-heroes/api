using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

public sealed class OptionsConfigurationConventionTests
{
    private const string ApplicationAssemblySuffix = ".Application";
    private const string InfrastructureAssemblySuffix = ".Infrastructure";

    [Fact(
        DisplayName = "Application options should be accessible and have one validator when infrastructure is scanned")]
    public async Task ApplicationOptions_Should_BeAccessibleAndHaveOneValidator_When_InfrastructureIsScanned()
    {
        var context = await ProductionSourceDocumentDiscovery.GetContextAsync();
        var optionsByAssembly = GetConfigurationOptionsTypes()
            .GroupBy(type => type.Assembly.GetName().Name!)
            .Where(group => group.Key.EndsWith(ApplicationAssemblySuffix, StringComparison.Ordinal));

        foreach (var group in optionsByAssembly)
        {
            var application = Assert.Single(context.Solution.Projects, project => project.AssemblyName == group.Key);
            var infrastructureName = GetRegistrationAssemblyName(group.Key);
            var infrastructure = Assert.Single(
                context.Solution.Projects,
                project => project.AssemblyName == infrastructureName);

            Assert.Contains(infrastructure.ProjectReferences, reference => reference.ProjectId == application.Id);

            var compilation = await infrastructure.GetCompilationAsync(TestContext.Current.CancellationToken);
            Assert.NotNull(compilation);
            var reference = Assert.Single(
                compilation.SourceModule.ReferencedAssemblySymbols,
                assembly => assembly.Name == group.Key);
            var assembly = Assert.Single(
                ArchitectureDefinition.s_productionAssemblies,
                candidate => candidate.GetName().Name == infrastructureName);
            var infrastructureTypes = assembly.GetTypes();

            foreach (var type in group)
            {
                var options = reference.GetTypeByMetadataName(type.FullName!);
                Assert.True(
                    options is not null && compilation.IsSymbolAccessibleWithin(options, compilation.Assembly),
                    $"{infrastructureName} must be able to access {type.FullName}.");
                Assert.Single(
                    infrastructureTypes,
                    candidate => IsValidatorNameMatch(candidate, type, infrastructureName));
            }
        }
    }

    [Fact(DisplayName = "Configuration options should use ValidateOnStart when registered in another project")]
    public async Task ConfigurationOptions_Should_UseValidateOnStart_When_RegisteredInAnotherProject()
    {
        var optionsTypes = GetConfigurationOptionsTypes();
        var violations = await ProductionSourceDocumentDiscovery.GetItemsAsync(
            (root, document) => GetExternalRegistrationViolationsAsync(root, document, optionsTypes));

        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }

    private static bool IsValidatorNameMatch(Type candidate, Type options, string infrastructureName)
    {
        var prefix = infrastructureName + ".";
        return !candidate.IsNested
            && candidate.Name == options.Name + "Validator"
            && candidate.Namespace is { } ns
            && ns.StartsWith(prefix, StringComparison.Ordinal)
            && ns[prefix.Length..].Split('.') is [_, "Options", var name]
            && name == options.Name[..^"Options".Length];
    }

    private static string GetRegistrationAssemblyName(string assemblyName)
    {
        return assemblyName.EndsWith(ApplicationAssemblySuffix, StringComparison.Ordinal)
            ? assemblyName[..^ApplicationAssemblySuffix.Length] + InfrastructureAssemblySuffix
            : assemblyName;
    }

    private static Type[] GetConfigurationOptionsTypes()
    {
        return
        [
            .. ArchitectureDefinition.s_productionAssemblies
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type is { IsClass: true, IsAbstract: false }
                    && type.Name.EndsWith("Options", StringComparison.Ordinal)
                    && type.GetField(
                        "SectionName",
                        BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Static)
                        is { IsLiteral: true, FieldType: var fieldType }
                    && fieldType == typeof(string))
        ];
    }

    private static async Task<string[]> GetExternalRegistrationViolationsAsync(
        string repositoryRoot,
        Document document,
        Type[] optionsTypes)
    {
        var root = await document.GetSyntaxRootAsync();
        if (root is null)
        {
            return [];
        }

        var violations = new List<string>();
        foreach (var call in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var method = call.Expression is MemberAccessExpressionSyntax member ? member.Name : call.Expression;
            if (method is not GenericNameSyntax { Identifier.ValueText: "AddOptions" } || HasStartupValidation(call))
            {
                continue;
            }

            var model = await document.GetSemanticModelAsync();
            if (model?.GetSymbolInfo(call).Symbol is not IMethodSymbol { TypeArguments: [INamedTypeSymbol options] }
                || GetRegistrationAssemblyName(options.ContainingAssembly.Name) == document.Project.AssemblyName
                || !optionsTypes.Any(type => SymbolEqualityComparer.Default.Equals(
                    options,
                    model.Compilation.GetTypeByMetadataName(type.FullName!))))
            {
                continue;
            }

            var line = call.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            violations.Add($"{Path.GetRelativePath(repositoryRoot, document.FilePath!)}:{line} "
                + $"must call ValidateOnStart() for {options}.");
        }

        return [.. violations];
    }

    private static bool HasStartupValidation(InvocationExpressionSyntax call)
    {
        while (call.Parent is MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax next } member)
        {
            if (member.Name.Identifier.ValueText == "ValidateOnStart")
            {
                return true;
            }

            call = next;
        }

        return false;
    }
}
