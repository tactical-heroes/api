using System.Reflection;

using Microsoft.CodeAnalysis;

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
}
