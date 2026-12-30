using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Definitions;

internal static class InfrastructurePersistenceConvention
{
    private const string SourceDirectoryName = "src";

    internal static Type[] GetConcreteInfrastructureTypes(
        Func<Type, bool> predicate)
    {
        return
        [
            .. ArchitectureDefinition.s_modules
                .Select(module =>
                    ArchitectureDefinition.s_productionAssemblies.Single(
                        assembly => string.Equals(
                            assembly.GetName().Name,
                            module.InfrastructureAssemblyName,
                            StringComparison.Ordinal)))
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type =>
                    type is { IsClass: true, IsAbstract: false }
                        && predicate(type))
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
        ];
    }

    internal static Type? GetClosedGenericBaseType(
        Type type,
        Type openGenericType)
    {
        for (var currentType = type;
             currentType is not null;
             currentType = currentType.BaseType)
        {
            if (currentType.IsGenericType
                && currentType.GetGenericTypeDefinition() == openGenericType)
            {
                return currentType;
            }
        }

        return null;
    }

    internal static Type? GetClosedGenericInterface(
        Type type,
        Type openGenericType)
    {
        return type
            .GetInterfaces()
            .Append(type)
            .FirstOrDefault(candidate =>
                candidate.IsGenericType
                    && candidate.GetGenericTypeDefinition() == openGenericType);
    }

    internal static ModuleArchitecture GetModule(Type infrastructureType)
    {
        var assemblyName = infrastructureType.Assembly.GetName().Name
            ?? throw new InvalidOperationException(
                $"Could not determine assembly for "
                    + $"'{infrastructureType.FullName}'.");

        return ArchitectureDefinition.s_modules.Single(module =>
            string.Equals(
                module.InfrastructureAssemblyName,
                assemblyName,
                StringComparison.Ordinal));
    }

    internal static string GetModuleShortName(ModuleArchitecture module)
    {
        return module.Name[(module.Name.LastIndexOf('.') + 1)..];
    }

    internal static string[] FindSourceFiles(Type type)
    {
        var projectDirectory = GetProjectDirectory(type);
        var expectedNamespace = type.Namespace
            ?? throw new InvalidOperationException(
                $"Type '{type.FullName}' does not have a namespace.");

        return
        [
            .. Directory
                .EnumerateFiles(
                    projectDirectory,
                    "*.cs",
                    SearchOption.AllDirectories)
                .Where(path =>
                    !HasPathSegment(path, "bin")
                        && !HasPathSegment(path, "obj"))
                .Where(path => DeclaresType(
                    path,
                    expectedNamespace,
                    type.Name.Split('`')[0]))
                .Order(StringComparer.OrdinalIgnoreCase)
        ];
    }

    internal static string GetProjectDirectory(Type type)
    {
        var module = GetModule(type);

        return Path.Combine(
            FindRepositoryRoot(),
            SourceDirectoryName,
            ArchitectureDefinition.ModulesDirectoryName,
            GetModuleShortName(module),
            module.InfrastructureAssemblyName);
    }

    private static bool DeclaresType(
        string sourceFile,
        string expectedNamespace,
        string expectedTypeName)
    {
        var syntaxRoot = CSharpSyntaxTree
            .ParseText(File.ReadAllText(sourceFile))
            .GetRoot();

        return syntaxRoot
            .DescendantNodes()
            .OfType<BaseTypeDeclarationSyntax>()
            .Any(declaration =>
                string.Equals(
                    declaration.Identifier.ValueText,
                    expectedTypeName,
                    StringComparison.Ordinal)
                    && string.Equals(
                        GetNamespace(declaration),
                        expectedNamespace,
                        StringComparison.Ordinal));
    }

    private static string GetNamespace(
        BaseTypeDeclarationSyntax declaration)
    {
        return string.Join(
            ".",
            declaration
                .Ancestors()
                .OfType<BaseNamespaceDeclarationSyntax>()
                .Reverse()
                .Select(namespaceDeclaration =>
                    namespaceDeclaration.Name.ToString()));
    }

    private static bool HasPathSegment(
        string path,
        string segment)
    {
        return path
            .Split(
                [
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar
                ],
                StringSplitOptions.RemoveEmptyEntries)
            .Contains(segment, StringComparer.OrdinalIgnoreCase);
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
