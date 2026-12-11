using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

using PANiXiDA.TacticalHeroes.ArchitectureTests.Global;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Presentation;

public sealed class EndpointBehaviorConventionTests
{
    [Fact(DisplayName = "Mediator calls should exist when presentation endpoints are scanned")]
    public async Task MediatorCalls_Should_Exist_When_PresentationEndpointsAreScanned()
    {
        var calls = await MediatorSourceDiscovery.GetCallsAsync();

        Assert.NotEmpty(calls);
    }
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
