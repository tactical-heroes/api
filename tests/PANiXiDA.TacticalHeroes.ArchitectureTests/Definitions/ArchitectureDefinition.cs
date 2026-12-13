using System.Text.Json;
using System.Text.RegularExpressions;

using ReflectionAssembly = System.Reflection.Assembly;
using ReflectionAssemblyName = System.Reflection.AssemblyName;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Definitions;

internal static class ArchitectureDefinition
{
    internal const string ModulesDirectoryName = "Modules";

    internal const string CommonAssemblyName = "PANiXiDA.TacticalHeroes.Common";

    private const string ContractsLayerSuffix = ".Contracts";
    private const string DomainLayerSuffix = ".Domain";
    private const string ApplicationLayerSuffix = ".Application";
    private const string InfrastructureLayerSuffix = ".Infrastructure";
    private const string PresentationLayerSuffix = ".Presentation";
    private const string HostLayerSuffix = ".Host";

    internal static readonly IReadOnlyCollection<ReflectionAssembly> s_productionAssemblies;

    internal static readonly IReadOnlyCollection<ModuleArchitecture> s_modules;

    internal static readonly IReadOnlyCollection<string> s_moduleDiscoveryErrors;

    private static readonly IReadOnlyCollection<string> s_productionAssemblyNames;

    private static readonly ModuleDiscoveryResult s_moduleDiscoveryResult;

    static ArchitectureDefinition()
    {
        s_productionAssemblies = LoadProductionAssemblies();

        s_productionAssemblyNames = [.. s_productionAssemblies
            .Select(assembly => assembly.GetName().Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Cast<string>()];

        s_moduleDiscoveryResult = DiscoverModules(s_productionAssemblyNames);

        s_modules = s_moduleDiscoveryResult.Modules;

        s_moduleDiscoveryErrors = s_moduleDiscoveryResult.Errors;
    }

    internal static string IncludeNamespaceSegment(string namespaceSegment)
    {
        return $".*\\.{Regex.Escape(namespaceSegment)}(\\..*)?$";
    }

    private static ReflectionAssembly[] LoadProductionAssemblies()
    {
        return [.. GetProjectAssemblyNames()
            .Where(IsArchitecturalAssemblyName)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(LoadAssembly)];
    }

    private static string[] GetProjectAssemblyNames()
    {
        var executingAssemblyName = ReflectionAssembly.GetExecutingAssembly().GetName().Name;
        var depsFilePath = Path.Combine(
            AppContext.BaseDirectory,
            $"{executingAssemblyName}.deps.json");

        using var depsFile = File.OpenRead(depsFilePath);
        using var depsDocument = JsonDocument.Parse(depsFile);

        return [.. depsDocument.RootElement
            .GetProperty("libraries")
            .EnumerateObject()
            .Where(library =>
                library.Value.TryGetProperty("type", out var type)
                    && type.GetString() == "project")
            .Select(library => library.Name.Split('/')[0])
            .Where(assemblyName => assemblyName != executingAssemblyName)];
    }

    private static bool IsArchitecturalAssemblyName(string assemblyName)
    {
        return IsLayerAssemblyName(assemblyName)
            || assemblyName == CommonAssemblyName
            || assemblyName.EndsWith(HostLayerSuffix, StringComparison.Ordinal);
    }

    private static bool IsLayerAssemblyName(string assemblyName)
    {
        return assemblyName.EndsWith(ContractsLayerSuffix, StringComparison.Ordinal)
            || assemblyName.EndsWith(DomainLayerSuffix, StringComparison.Ordinal)
            || assemblyName.EndsWith(ApplicationLayerSuffix, StringComparison.Ordinal)
            || assemblyName.EndsWith(InfrastructureLayerSuffix, StringComparison.Ordinal)
            || assemblyName.EndsWith(PresentationLayerSuffix, StringComparison.Ordinal);
    }

    private static ReflectionAssembly LoadAssembly(string assemblyName)
    {
        var assemblyPath = Path.Combine(AppContext.BaseDirectory, $"{assemblyName}.dll");

        if (!File.Exists(assemblyPath))
        {
            throw new FileNotFoundException(
                $"Project assembly '{assemblyName}' was not found in architecture test output.",
                assemblyPath);
        }

        var assemblyNameFromPath = ReflectionAssemblyName.GetAssemblyName(assemblyPath);

        return ReflectionAssembly.Load(assemblyNameFromPath);
    }

    private static ModuleDiscoveryResult DiscoverModules(
        IReadOnlyCollection<string> assemblyNames)
    {
        var modules = assemblyNames
            .Where(IsLayerAssemblyName)
            .GroupBy(GetModuleName)
            .Select(CreateModuleArchitecture)
            .ToArray();

        return new ModuleDiscoveryResult(
            [.. modules.Where(module => module.Error is null).Select(module => module.Module!)],
            [.. modules.Where(module => module.Error is not null).Select(module => module.Error!)]);
    }

    private static string GetModuleName(string assemblyName)
    {
        var layerSuffix = GetLayerSuffix(assemblyName);

        return assemblyName[..^layerSuffix.Length];
    }

    private static string GetLayerSuffix(string assemblyName)
    {
        return new[]
            {
                ContractsLayerSuffix,
                DomainLayerSuffix,
                ApplicationLayerSuffix,
                InfrastructureLayerSuffix,
                PresentationLayerSuffix
            }
            .Single(suffix => assemblyName.EndsWith(suffix, StringComparison.Ordinal));
    }

    private static (ModuleArchitecture? Module, string? Error) CreateModuleArchitecture(
        IGrouping<string, string> moduleAssemblies)
    {
        var assemblies = moduleAssemblies.ToDictionary(GetLayerSuffix, StringComparer.Ordinal);
        var missingLayers = new[]
            {
                ContractsLayerSuffix,
                DomainLayerSuffix,
                ApplicationLayerSuffix,
                InfrastructureLayerSuffix,
                PresentationLayerSuffix
            }
            .Where(layerSuffix => !assemblies.ContainsKey(layerSuffix))
            .ToArray();

        if (missingLayers.Length > 0)
        {
            return (
                null,
                $"Module '{moduleAssemblies.Key}' is missing layer assemblies: {string.Join(", ", missingLayers)}.");
        }

        return (
            new ModuleArchitecture(
                moduleAssemblies.Key,
                assemblies[ContractsLayerSuffix],
                assemblies[DomainLayerSuffix],
                assemblies[ApplicationLayerSuffix],
                assemblies[InfrastructureLayerSuffix],
                assemblies[PresentationLayerSuffix]),
            null);
    }
}
