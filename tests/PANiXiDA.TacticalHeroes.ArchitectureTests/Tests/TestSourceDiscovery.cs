using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Tests;

internal static class TestSourceDiscovery
{
    private const string SourceDirectoryName = "src";
    private const string TestsDirectoryName = "tests";

    public static TestMethodSource[] GetTestMethods()
    {
        var repositoryRoot = FindRepositoryRoot();
        var testsRoot = Path.Combine(repositoryRoot, TestsDirectoryName);

        return
        [
            .. Directory
                .EnumerateFiles(
                    testsRoot,
                    "*.cs",
                    SearchOption.AllDirectories)
                .Where(IsSourceFile)
                .OrderBy(path => path, StringComparer.Ordinal)
                .SelectMany(path =>
                    GetTestMethods(repositoryRoot, path))
        ];
    }

    private static IEnumerable<TestMethodSource> GetTestMethods(
        string repositoryRoot,
        string path)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(File.ReadAllText(path));
        var root = syntaxTree.GetRoot();

        return root
            .DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .Where(method => method.AttributeLists
                .SelectMany(attributeList => attributeList.Attributes)
                .Any(IsTestAttribute))
            .Select(method => new TestMethodSource(
                RelativePath: Path.GetRelativePath(repositoryRoot, path),
                Name: method.Identifier.ValueText));
    }

    private static bool IsTestAttribute(AttributeSyntax attribute)
    {
        var name = attribute.Name switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            QualifiedNameSyntax qualifiedName => qualifiedName.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax aliasQualifiedName =>
                aliasQualifiedName.Name.Identifier.ValueText,
            _ => attribute.Name.ToString()
        };

        return name is "Fact" or "FactAttribute" or "Theory" or "TheoryAttribute";
    }

    private static bool IsSourceFile(string path)
    {
        return !path
            .Split(
                [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                StringSplitOptions.RemoveEmptyEntries)
            .Any(segment =>
                string.Equals(segment, "bin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(segment, "obj", StringComparison.OrdinalIgnoreCase));
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (Directory.Exists(Path.Combine(
                directory.FullName,
                SourceDirectoryName))
                && Directory.Exists(Path.Combine(
                    directory.FullName,
                    TestsDirectoryName)))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException(
            $"Could not find repository root containing "
                + $"'{SourceDirectoryName}' and '{TestsDirectoryName}' directories.");
    }
}

internal sealed record TestMethodSource(string RelativePath, string Name);
