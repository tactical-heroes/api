using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Presentation;

public sealed class EndpointMappingConventionTests
{
    [Fact(DisplayName = "Endpoint mappings should not repeat matching group authorization when authorization matches")]
    public async Task EndpointMappings_Should_NotRepeatGroupAuthorization_When_AuthorizationMatches()
    {
        var mappings = await EndpointMappingSourceDiscovery.GetMappingsAsync();
        var violations = mappings
            .SelectMany(mapping => mapping.EndpointAuthorizationDeclarations
                .Intersect(
                    mapping.GroupAuthorizationDeclarations,
                    StringComparer.Ordinal)
                .Select(authorization =>
                    $"{mapping.RelativePath}:{mapping.LineNumber}: "
                        + $"{mapping.Endpoint.FullName} repeats group "
                        + $"authorization '{authorization}'."))
            .ToArray();

        Assert.NotEmpty(mappings);
        Assert.True(
            violations.Length == 0,
            $"Duplicate endpoint group authorization:"
                + $"{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }
}

internal static class EndpointMappingSourceDiscovery
{
    private const string EndpointMapBuilderTypeName =
        "PANiXiDA.Core.Presentation.Http.Endpoints.EndpointMapBuilder";

    private const string EndpointInterfaceName = "IEndpoint";
    private const string EndpointGroupInterfaceName = "IEndpointGroup";

    private const string EndpointInterfaceNamespace =
        "PANiXiDA.Core.Presentation.Http.Endpoints";

    private const string PresentationAssemblySuffix = ".Presentation";

    private static readonly Lazy<Task<EndpointMapping[]>> s_mappings =
        new(CreateMappingsAsync);

    internal static Task<EndpointMapping[]> GetMappingsAsync()
    {
        return s_mappings.Value;
    }

    private static async Task<EndpointMapping[]> CreateMappingsAsync()
    {
        var documents = await ProductionSourceDocumentDiscovery
            .GetItemsAsync(GetDocumentMappingsAsync);
        var groupAuthorization = documents
            .SelectMany(document => document.GroupAuthorization)
            .ToDictionary(
                authorization => authorization.TypeName,
                authorization => authorization,
                StringComparer.Ordinal);
        var endpointTypes = PresentationArchitectureConvention
            .GetEndpoints()
            .ToDictionary(
                type => type.FullName
                    ?? throw new InvalidOperationException(
                        $"Endpoint '{type}' does not have a full name."),
                StringComparer.Ordinal);

        return
        [
            .. documents
                .SelectMany(document => document.Mappings)
                .Select(mapping => CreateMapping(
                    mapping,
                    endpointTypes,
                    groupAuthorization))
                .OrderBy(
                    mapping => mapping.Endpoint.FullName,
                    StringComparer.Ordinal)
                .ThenBy(mapping => mapping.Position)
        ];
    }

    private static EndpointMapping CreateMapping(
        EndpointMappingSource source,
        Dictionary<string, Type> endpointTypes,
        IReadOnlyDictionary<string, EndpointGroupAuthorization>
            groupAuthorization)
    {
        var endpoint = endpointTypes[source.EndpointTypeName];
        var endpointGroup =
            PresentationArchitectureConvention.GetEndpointGroup(endpoint);
        var endpointGroupName = endpointGroup.FullName
            ?? throw new InvalidOperationException(
                $"Endpoint group '{endpointGroup}' does not have a full "
                    + $"name.");
        var endpointGroupAuthorization =
            groupAuthorization.GetValueOrDefault(endpointGroupName);

        return new EndpointMapping(
            Endpoint: endpoint,
            RelativePath: source.RelativePath,
            LineNumber: source.LineNumber,
            Position: source.Position,
            EndpointAuthorizationDeclarations:
                source.AuthorizationDeclarations,
            GroupAuthorizationDeclarations:
                endpointGroupAuthorization?.AuthorizationDeclarations ?? []);
    }

    private static async Task<EndpointMappingDocument[]>
        GetDocumentMappingsAsync(
            string repositoryRoot,
            Document document)
    {
        if (document.Project.AssemblyName?.EndsWith(
            PresentationAssemblySuffix,
            StringComparison.Ordinal) != true)
        {
            return [];
        }

        var root = await document.GetSyntaxRootAsync();
        var semanticModel = await document.GetSemanticModelAsync();
        var sourceFile = document.FilePath;

        if (root is null
            || semanticModel is null
            || sourceFile is null)
        {
            return [];
        }

        var relativePath = Path.GetRelativePath(
            repositoryRoot,
            sourceFile);
        var typeDeclarations = root
            .DescendantNodes()
            .OfType<TypeDeclarationSyntax>()
            .Select(
                declaration => new
                {
                    Declaration = declaration,
                    Symbol = semanticModel.GetDeclaredSymbol(declaration)
            as INamedTypeSymbol
                })
            .Where(target => target.Symbol is not null)
            .ToArray();
        var mappings = typeDeclarations
            .Where(target => Implements(
                target.Symbol!,
                EndpointInterfaceName))
            .SelectMany(target => GetEndpointMappings(
                relativePath,
                semanticModel,
                target.Declaration,
                target.Symbol!))
            .ToArray();
        var groupAuthorization = typeDeclarations
            .Where(target => Implements(
                target.Symbol!,
                EndpointGroupInterfaceName))
            .Select(target => new EndpointGroupAuthorization(
                TypeName: target.Symbol!.ToDisplayString(),
                AuthorizationDeclarations: GetAuthorizationDeclarations(
                    semanticModel,
                    target.Declaration)))
            .ToArray();

        return
        [
            new EndpointMappingDocument(
                Mappings: mappings,
                GroupAuthorization: groupAuthorization)
        ];
    }

    private static IEnumerable<EndpointMappingSource> GetEndpointMappings(
        string relativePath,
        SemanticModel semanticModel,
        TypeDeclarationSyntax declaration,
        INamedTypeSymbol endpointType)
    {
        return declaration
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Select(
                invocation => new
                {
                    Invocation = invocation,
                    Operation = semanticModel.GetOperation(invocation)
            as IInvocationOperation
                })
            .Where(target =>
                target.Operation is not null
                    && target.Invocation.Expression is MemberAccessExpressionSyntax memberAccess
                    && semanticModel.GetTypeInfo(memberAccess.Expression).Type?
                        .ToDisplayString() == EndpointMapBuilderTypeName)
            .Select(target => new EndpointMappingSource(
                EndpointTypeName: endpointType.ToDisplayString(),
                RelativePath: relativePath,
                LineNumber: target.Invocation
                    .GetLocation()
                    .GetLineSpan()
                    .StartLinePosition.Line
                    + 1,
                Position: target.Invocation.SpanStart,
                AuthorizationDeclarations: GetAuthorizationDeclarations(
                    semanticModel,
                    GetMappingStatement(target.Invocation))));
    }

    private static string[] GetAuthorizationDeclarations(
        SemanticModel semanticModel,
        SyntaxNode node)
    {
        return
        [
            .. node
                .DescendantNodesAndSelf()
                .OfType<InvocationExpressionSyntax>()
                .Select(
                    invocation => new
                    {
                        Invocation = invocation,
                        Operation = semanticModel.GetOperation(invocation)
            as IInvocationOperation
                    })
                .Where(target => target.Operation?.TargetMethod.Name is
                    "RequireAuthorization" or "AllowAnonymous")
                .Select(target =>
                    $"{target.Operation!.TargetMethod.Name}("
                        + string.Join(
                            ",",
                            target.Invocation.ArgumentList.Arguments.Select(argument =>
                                argument.Expression
                                    .NormalizeWhitespace()
                                    .ToFullString()))
                        + ")")
                .Distinct(StringComparer.Ordinal)
        ];
    }

    private static SyntaxNode GetMappingStatement(
        InvocationExpressionSyntax invocation)
    {
        var statement = invocation.Ancestors()
            .OfType<ExpressionStatementSyntax>()
            .FirstOrDefault();

        return statement is null
            ? invocation
            : statement;
    }

    private static bool Implements(
        INamedTypeSymbol type,
        string interfaceTypeName)
    {
        return type.AllInterfaces.Any(interfaceType =>
            string.Equals(
                interfaceType.Name,
                interfaceTypeName,
                StringComparison.Ordinal)
                && string.Equals(
                    interfaceType.ContainingNamespace.ToDisplayString(),
                    EndpointInterfaceNamespace,
                    StringComparison.Ordinal));
    }
}

internal sealed record EndpointMapping(
    Type Endpoint,
    string RelativePath,
    int LineNumber,
    int Position,
    string[] EndpointAuthorizationDeclarations,
    string[] GroupAuthorizationDeclarations);

internal sealed record EndpointMappingDocument(
    EndpointMappingSource[] Mappings,
    EndpointGroupAuthorization[] GroupAuthorization);

internal sealed record EndpointMappingSource(
    string EndpointTypeName,
    string RelativePath,
    int LineNumber,
    int Position,
    string[] AuthorizationDeclarations);

internal sealed record EndpointGroupAuthorization(
    string TypeName,
    string[] AuthorizationDeclarations);
