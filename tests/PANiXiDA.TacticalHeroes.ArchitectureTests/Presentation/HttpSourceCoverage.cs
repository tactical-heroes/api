using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using PANiXiDA.Core.Presentation.Http.Endpoints;

using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Presentation;

internal sealed class HttpSourceCoverage
{
    private static readonly string[] s_generatedFileSuffixes =
    [
        ".designer.cs",
        ".g.cs",
        ".g.i.cs",
        ".generated.cs"
    ];

    private static readonly Lazy<Task<HttpSourceCoverage>> s_coverage = new(CreateAsync);

    private readonly ILookup<(string Assembly, string Name), HttpType> _types;

    private HttpSourceCoverage(IEnumerable<HttpType> types)
    {
        _types = types.ToLookup(type => (type.Assembly, type.Name));
    }

    internal static Task<HttpSourceCoverage> GetAsync() => s_coverage.Value;

    internal static bool IsAuthoredSource(Document document, SyntaxNode root)
    {
        return document.Project.AssemblyName?.EndsWith(".Presentation", StringComparison.Ordinal) == true
            && document.FilePath is { } path
            && !s_generatedFileSuffixes.Any(suffix => path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            && !Path.GetFileName(path).StartsWith("TemporaryGeneratedFile_", StringComparison.OrdinalIgnoreCase)
            && !root.ContainsDirectives
            && !root.GetLeadingTrivia().ToFullString().Contains("generated", StringComparison.OrdinalIgnoreCase)
            && !IsMarkedGenerated(document, root.SyntaxTree);
    }

    internal static bool CoversEndpointMethod(
        INamedTypeSymbol endpoint,
        InvocationExpressionSyntax invocation,
        SemanticModel model)
    {
        var method = invocation.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (endpoint is not { TypeKind: TypeKind.Class, IsAbstract: false, ContainingType: null }
            || endpoint.Locations[0].SourceTree != invocation.SyntaxTree
            || HasGeneratedCodeAttribute(endpoint)
            || invocation.FirstAncestorOrSelf<TypeDeclarationSyntax>() != method?.Parent
            || (method?.Body?.Span.Contains(invocation.Span) != true
                && method?.ExpressionBody?.Span.Contains(invocation.Span) != true))
        {
            return false;
        }

        return model.GetDeclaredSymbol(method!) is IMethodSymbol symbol
            && SymbolEqualityComparer.Default.Equals(symbol.ContainingType, endpoint)
            && symbol.PartialDefinitionPart is null
            && symbol.PartialImplementationPart is null
            && !HasGeneratedCodeAttribute(symbol);
    }

    internal bool CoversGroup(Type type) => Find(type)?.IsGroup == true;

    internal bool CoversMapper(Type type) => Find(type)?.IsMapper == true;

    internal bool CoversProperty(Type type, Type contract, string name, bool constant = false)
    {
        return Find(type)?.Properties.Any(property =>
            property.Contract == contract.FullName
                && property.Name == name
                && (!constant || property.IsConstant)) == true;
    }

    private static bool IsMarkedGenerated(Document document, SyntaxTree tree)
    {
        var options = document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree);
        return options.TryGetValue("generated_code", out var generated)
            && string.Equals(generated, "true", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<HttpSourceCoverage> CreateAsync() =>
        new(await ProductionSourceDocumentDiscovery.GetItemsAsync(GetDocumentTypesAsync));

    private static async Task<HttpType[]> GetDocumentTypesAsync(string repositoryRoot, Document document)
    {
        var root = await document.GetSyntaxRootAsync();
        if (root is null || !IsAuthoredSource(document, root))
        {
            return [];
        }

        var model = await document.GetSemanticModelAsync();
        if (model is null)
        {
            return [];
        }

        var assembly = document.Project.AssemblyName!;
        return
        [
            .. root.DescendantNodes().OfType<TypeDeclarationSyntax>()
                .Select(declaration => model.GetDeclaredSymbol(declaration))
                .OfType<INamedTypeSymbol>()
                .Where(type => type is { TypeKind: TypeKind.Class, ContainingType: null, Arity: 0 }
                    && type.Locations[0].SourceTree == root.SyntaxTree
                    && !HasGeneratedCodeAttribute(type))
                .Distinct(SymbolEqualityComparer.Default)
                .OfType<INamedTypeSymbol>()
                .Select(type => GetTypeCoverage(assembly, type, model))
        ];
    }

    private static HttpType GetTypeCoverage(string assembly, INamedTypeSymbol type, SemanticModel model)
    {
        var contracts = type.AllInterfaces.Where(contract => contract.ToDisplayString() is
            "PANiXiDA.Core.Presentation.Http.Endpoints.IEndpoint"
            or "PANiXiDA.Core.Presentation.Http.Endpoints.IEndpointGroup")
            .ToArray();
        var properties = type.IsAbstract
            ? []
            : contracts.SelectMany(contract => GetCoveredProperties(type, contract, model)).ToArray();
        return new HttpType(
            Assembly: assembly,
            Name: type.ToDisplayString(),
            IsGroup: !type.IsAbstract && contracts.Any(contract => contract.Name == nameof(IEndpointGroup)),
            IsMapper: type.GetAttributes().Any(attribute =>
                attribute.AttributeClass?.ToDisplayString() == "Riok.Mapperly.Abstractions.MapperAttribute"),
            Properties: properties);
    }

    private static IEnumerable<HttpProperty> GetCoveredProperties(
        INamedTypeSymbol type,
        INamedTypeSymbol contract,
        SemanticModel model)
    {
        foreach (var member in contract.GetMembers().OfType<IPropertySymbol>())
        {
            if (type.FindImplementationForInterfaceMember(member) is IPropertySymbol property
                && SymbolEqualityComparer.Default.Equals(property.ContainingType, type)
                && property.DeclaredAccessibility == Accessibility.Public
                && !HasGeneratedCodeAttribute(property)
                && property.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is PropertyDeclarationSyntax syntax
                && syntax.SyntaxTree == model.SyntaxTree)
            {
                var value = GetConstantCandidate(property, syntax);
                yield return new HttpProperty(
                    Contract: contract.ToDisplayString(),
                    Name: property.Name,
                    IsConstant: value is not null
                        && model.GetConstantValue(value) is { HasValue: true, Value: null or string });
            }
        }
    }

    private static ExpressionSyntax? GetConstantCandidate(IPropertySymbol property, PropertyDeclarationSyntax syntax)
    {
        if (syntax.ExpressionBody is { } expression)
        {
            return expression.Expression;
        }

        var getter = syntax.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.Keyword.ValueText == "get");
        return getter switch
        {
            { ExpressionBody: { } body } => body.Expression,
            { Body.Statements: [ReturnStatementSyntax statement] } => statement.Expression,
            { Body: null } when property.SetMethod is null
                && property.ContainingType.InstanceConstructors.All(constructor => constructor.IsImplicitlyDeclared) =>
                syntax.Initializer?.Value,
            _ => null
        };
    }

    private static bool HasGeneratedCodeAttribute(ISymbol symbol) =>
        symbol.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() is
            "System.CodeDom.Compiler.GeneratedCodeAttribute"
            or "System.Runtime.CompilerServices.CompilerGeneratedAttribute");

    private HttpType? Find(Type type) =>
        _types[(type.Assembly.GetName().Name!, type.FullName!)].SingleOrDefault();

    private sealed record HttpType(
        string Assembly,
        string Name,
        bool IsGroup,
        bool IsMapper,
        HttpProperty[] Properties);

    private sealed record HttpProperty(string Contract, string Name, bool IsConstant);
}
