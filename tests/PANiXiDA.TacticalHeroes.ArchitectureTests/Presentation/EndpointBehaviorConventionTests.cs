using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Presentation;

public sealed class EndpointBehaviorConventionTests
{
    [Fact(DisplayName = "CreatedAtRoute calls should use named route arguments when declared")]
    public async Task CreatedAtRouteCalls_Should_UseNamedRouteArguments_When_Declared()
    {
        var coveredCalls = (await ProductionSourceDocumentDiscovery.GetItemsAsync(GetCoveredCreatedAtRouteCallsAsync))
            .ToHashSet();
        var createdAtRouteCalls = GetEndpointInvocations("CreatedAtRoute");
        var violations = createdAtRouteCalls
            .Where(call => !UsesEndpointRouteName(
                call.Invocation,
                coveredCalls.Contains((call.SourceFile, call.Invocation.SpanStart))))
            .Select(call =>
                $"{call.Endpoint.FullName} must pass the named routeName argument as "
                    + $"new <Target>Endpoint().Name at "
                    + $"'{Path.GetFileName(call.SourceFile)}:"
                    + $"{GetLineNumber(call.Invocation)}'.")
            .ToArray();

        Assert.NotEmpty(createdAtRouteCalls);
        Assert.True(
            violations.Length == 0,
            $"CreatedAtRoute route name violations:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    [Fact(DisplayName = "Mediator calls should exist when Presentation endpoints are scanned")]
    public async Task MediatorCalls_Should_Exist_When_PresentationEndpointsAreScanned()
    {
        var calls = await MediatorSourceDiscovery.GetCallsAsync();

        Assert.NotEmpty(calls);
    }

    private static EndpointInvocation[] GetEndpointInvocations(
        string methodName)
    {
        return
        [
            .. PresentationArchitectureConvention
                .GetEndpoints()
                .SelectMany(endpoint =>
                    PresentationArchitectureConvention
                        .GetSourceSyntax(endpoint)
                        .SelectMany(source => source.Root
                            .DescendantNodes()
                            .OfType<InvocationExpressionSyntax>()
                            .Where(invocation => string.Equals(
                                GetInvocationName(invocation),
                                methodName,
                                StringComparison.Ordinal))
                            .Select(invocation => new EndpointInvocation(
                                Endpoint: endpoint,
                                SourceFile: source.SourceFile,
                                Invocation: invocation))))
        ];
    }

    private static async Task<(string Path, int Position)[]> GetCoveredCreatedAtRouteCallsAsync(
        string repositoryRoot,
        Document document)
    {
        var root = await document.GetSyntaxRootAsync();
        if (root is null || !HttpSourceCoverage.IsAuthoredSource(document, root))
        {
            return [];
        }

        var model = await document.GetSemanticModelAsync();
        if (model is null)
        {
            return [];
        }

        return
        [
            .. root.DescendantNodes().OfType<InvocationExpressionSyntax>()
                .Where(invocation => GetInvocationName(invocation) == "CreatedAtRoute")
                .Where(invocation => model.GetOperation(invocation) is IInvocationOperation operation
                    && operation.TargetMethod.ContainingType.ToDisplayString() is
                        "Microsoft.AspNetCore.Http.Results" or "Microsoft.AspNetCore.Http.TypedResults"
                    && invocation.FirstAncestorOrSelf<TypeDeclarationSyntax>() is { } declaration
                    && model.GetDeclaredSymbol(declaration) is INamedTypeSymbol endpoint
                    && MediatorSourceDiscovery.IsEndpoint(endpoint)
                    && HttpSourceCoverage.CoversEndpointMethod(endpoint, invocation, model))
                .Select(invocation => (document.FilePath!, invocation.SpanStart))
        ];
    }

    private static bool UsesEndpointRouteName(InvocationExpressionSyntax invocation, bool coveredByAnalyzer)
    {
        var routeNameArgument = invocation.ArgumentList.Arguments
            .SingleOrDefault(argument => string.Equals(
                argument.NameColon?.Name.Identifier.ValueText,
                "routeName",
                StringComparison.Ordinal));

        var usesTypedName = routeNameArgument?.Expression is
            MemberAccessExpressionSyntax
        {
            Expression: ObjectCreationExpressionSyntax objectCreation,
            Name.Identifier.ValueText: "Name"
        }
            && objectCreation.Type.ToString().EndsWith(
                "Endpoint",
                StringComparison.Ordinal);

        return routeNameArgument is not null && (coveredByAnalyzer || usesTypedName);
    }

    private static string? GetInvocationName(
        InvocationExpressionSyntax invocation)
    {
        return invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess =>
                memberAccess.Name.Identifier.ValueText,
            IdentifierNameSyntax identifier =>
                identifier.Identifier.ValueText,
            GenericNameSyntax genericName =>
                genericName.Identifier.ValueText,
            _ => null
        };
    }

    private static int GetLineNumber(
        Microsoft.CodeAnalysis.SyntaxNode node)
    {
        return node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
    }

    private sealed record EndpointInvocation(
        Type Endpoint,
        string SourceFile,
        InvocationExpressionSyntax Invocation);
}

internal static class MediatorSourceDiscovery
{
    private const string EndpointInterfaceNamespace =
        "PANiXiDA.Core.Presentation.Http.Endpoints";

    private const string MediatorTypeName =
        "PANiXiDA.Core.Application.Messaging.Mediator.IMediator";

    private const string PresentationAssemblySuffix = ".Presentation";

    private static readonly string[] s_mediatorMethodNames =
    [
        "QueryAsync",
        "SendAsync"
    ];

    private static readonly Lazy<Task<InvocationExpressionSyntax[]>> s_calls =
        new(() => ProductionSourceDocumentDiscovery.GetItemsAsync(GetDocumentCallsAsync));

    internal static Task<InvocationExpressionSyntax[]> GetCallsAsync()
    {
        return s_calls.Value;
    }

    internal static bool IsEndpoint(INamedTypeSymbol type)
    {
        return type.AllInterfaces.Any(interfaceType =>
            string.Equals(
                interfaceType.Name,
                "IEndpoint",
                StringComparison.Ordinal)
                && string.Equals(
                    interfaceType.ContainingNamespace.ToDisplayString(),
                    EndpointInterfaceNamespace,
                    StringComparison.Ordinal));
    }

    private static async Task<InvocationExpressionSyntax[]> GetDocumentCallsAsync(
        string repositoryRoot,
        Document document)
    {
        var presentationAssemblyName = document.Project.AssemblyName;

        if (presentationAssemblyName?.EndsWith(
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

        return GetMediatorCalls(semanticModel, root);
    }

    private static InvocationExpressionSyntax[] GetMediatorCalls(SemanticModel semanticModel, SyntaxNode root)
    {
        return
        [
            .. root
                .DescendantNodes()
                .OfType<InvocationExpressionSyntax>()
                .Select(invocation => new
                    {
                        Invocation = invocation,
                        Operation = semanticModel.GetOperation(invocation)
            as IInvocationOperation,
                        Endpoint = invocation.Ancestors()
                            .OfType<TypeDeclarationSyntax>()
                            .Select(declaration =>
                                semanticModel.GetDeclaredSymbol(declaration))
                            .OfType<INamedTypeSymbol>()
                            .FirstOrDefault(IsEndpoint)
                    })
                .Where(target =>
                    target.Operation is not null
                        && target.Endpoint is not null
                        && s_mediatorMethodNames.Contains(
                            target.Operation.TargetMethod.Name,
                            StringComparer.Ordinal)
                        && string.Equals(
                            target.Operation.TargetMethod.ContainingType
                                .ToDisplayString(),
                            MediatorTypeName,
                            StringComparison.Ordinal))
                .Select(target => target.Invocation)
        ];
    }
}
