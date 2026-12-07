using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Artifacts;

public sealed class DomainStaticMemberInventoryTests
{
    private const BindingFlags StaticMemberFlags = BindingFlags.Static
        | BindingFlags.Public
        | BindingFlags.NonPublic
        | BindingFlags.DeclaredOnly;

    [Fact(Explicit = true, DisplayName = "Domain static members should exist in the assembly when declared in source")]
    public async Task DomainStaticMembers_Should_ExistInAssembly_When_DeclaredInSource()
    {
        var members = await ProductionSourceDocumentDiscovery.GetItemsAsync(GetStaticMembersAsync);

        var missingMembers = members.Distinct()
            .GroupBy(member => member.AssemblyName, StringComparer.Ordinal)
            .SelectMany(GetMissingMembers)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(members);
        Assert.True(missingMembers.Length == 0, string.Join(Environment.NewLine, missingMembers));
    }

    private static IEnumerable<string> GetMissingMembers(IGrouping<string, StaticMember> members)
    {
        var assemblyPath = Path.Combine(AppContext.BaseDirectory, $"{members.Key}.dll");
        var assembly = Assembly.LoadFrom(assemblyPath);
        Assert.Equal(members.Key, assembly.GetName().Name);
        Assert.Equal(assemblyPath, assembly.Location);

        foreach (var member in members)
        {
            if (assembly.GetType(member.TypeName) is not { } type
                || type.Assembly != assembly
                || type.GetMember(member.Name, StaticMemberFlags).Length == 0)
            {
                yield return $"{members.Key}: {member.TypeName}.{member.Name} must exist in the assembly.";
            }
        }
    }

    private static async Task<StaticMember[]> GetStaticMembersAsync(string repositoryRoot, Document document)
    {
        if (document.Project.AssemblyName is not { } assemblyName
            || !assemblyName.EndsWith(".Domain", StringComparison.Ordinal))
        {
            return [];
        }

        var cancellationToken = TestContext.Current.CancellationToken;
        var root = await document.GetSyntaxRootAsync(cancellationToken);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken);

        if (root is null || semanticModel is null)
        {
            return [];
        }

        var members = new List<StaticMember>();

        foreach (var node in root.DescendantNodes())
        {
            var symbol = node switch
            {
                VariableDeclaratorSyntax { Parent.Parent: BaseFieldDeclarationSyntax } variable =>
                    semanticModel.GetDeclaredSymbol(variable, cancellationToken),
                PropertyDeclarationSyntax property => semanticModel.GetDeclaredSymbol(property, cancellationToken),
                EventDeclarationSyntax eventDeclaration =>
                    semanticModel.GetDeclaredSymbol(eventDeclaration, cancellationToken),
                MethodDeclarationSyntax method => semanticModel.GetDeclaredSymbol(method, cancellationToken),
                _ => null
            };

            if (symbol is not { IsStatic: true, ContainingType: { } owner })
            {
                continue;
            }

            var typeName = GetMetadataName(owner);
            members.Add(new StaticMember(assemblyName, typeName, symbol.MetadataName));

            if (symbol is IPropertySymbol)
            {
                foreach (var field in owner.GetMembers().OfType<IFieldSymbol>().Where(field =>
                    SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, symbol)))
                {
                    members.Add(new StaticMember(assemblyName, typeName, field.MetadataName));
                }
            }
        }

        return [.. members];
    }

    private static string GetMetadataName(INamedTypeSymbol type)
    {
        if (type.ContainingType is { } owner)
        {
            return $"{GetMetadataName(owner)}+{type.MetadataName}";
        }

        return type.ContainingNamespace.IsGlobalNamespace
            ? type.MetadataName
            : $"{type.ContainingNamespace}.{type.MetadataName}";
    }

    private sealed record StaticMember(string AssemblyName, string TypeName, string Name);
}
