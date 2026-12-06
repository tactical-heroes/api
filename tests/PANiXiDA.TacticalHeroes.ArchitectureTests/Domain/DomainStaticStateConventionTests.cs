using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Domain;

public sealed class DomainStaticStateConventionTests
{
    private const BindingFlags StaticMemberFlags = BindingFlags.Static
        | BindingFlags.Public
        | BindingFlags.NonPublic
        | BindingFlags.DeclaredOnly;

    [Fact(DisplayName = "Domain static members should satisfy the remaining reflection checks when declared in source")]
    public async Task DomainStaticMembers_Should_SatisfyReflectionChecks_When_DeclaredInSource()
    {
        var members = await ProductionSourceDocumentDiscovery.GetItemsAsync(GetStaticMembersAsync);

        Assert.NotEmpty(members);
        var violations = new List<string>();
        foreach (var member in members)
        {
            var reflectedMembers = member.Assembly.GetType(member.TypeName)?.GetMember(member.Name, StaticMemberFlags);
            Assert.True(
                reflectedMembers is { Length: > 0 },
                $"{member.Assembly.GetName().Name}: {member.TypeName}.{member.Name} must exist in the assembly.");

            if (member.RequiresStateCheck)
            {
                violations.AddRange(reflectedMembers.SelectMany(GetStateViolations));
            }
        }

        Assert.True(
            violations.Count == 0,
            string.Join(Environment.NewLine, violations.Distinct().Order(StringComparer.Ordinal)));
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

        var assembly = ArchitectureDefinition.s_productionAssemblies.Single(candidate =>
            candidate.GetName().Name == assemblyName);
        var generatedDocument = DomainSourceDeclarations.IsGeneratedDocument(document, root);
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

            var typeName = DomainSourceDeclarations.GetMetadataName(owner);
            var requiresStateCheck = generatedDocument
                || !DomainSourceDeclarations.HasAuthoredLocation(symbol, root.SyntaxTree, cancellationToken)
                || !await DomainSourceDeclarations.HasAuthoredDeclarationAsync(assemblyName, owner);
            members.Add(new StaticMember(assembly, typeName, symbol.MetadataName, requiresStateCheck));

            if (symbol is IPropertySymbol)
            {
                foreach (var field in owner.GetMembers().OfType<IFieldSymbol>().Where(field =>
                    SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, symbol)))
                {
                    members.Add(new StaticMember(assembly, typeName, field.MetadataName, requiresStateCheck));
                }
            }
        }

        return [.. members];
    }

    private static IEnumerable<string> GetStateViolations(MemberInfo member)
    {
        var name = $"{member.DeclaringType?.FullName}.{member.Name}";

        switch (member)
        {
            case FieldInfo { IsLiteral: false } field:
                if (!field.IsInitOnly)
                {
                    yield return $"{name} must be const or static readonly.";
                }

                foreach (var violation in DomainImmutableStateConvention.GetViolations(field.FieldType))
                {
                    yield return $"{name}: {violation}";
                }

                break;
            case PropertyInfo { SetMethod: not null }:
                yield return $"{name} must not declare a static setter.";
                break;
            case PropertyInfo { GetMethod: { } getter } when DomainImmutableStateConvention.ReturnsWritableReference(
                getter):
            case MethodInfo method when DomainImmutableStateConvention.ReturnsWritableReference(method):
                yield return $"{name} must not return a writable reference.";
                break;
            case EventInfo:
                yield return $"{name} must not declare a static event.";
                break;
        }
    }

    private sealed record StaticMember(Assembly Assembly, string TypeName, string Name, bool RequiresStateCheck);
}
