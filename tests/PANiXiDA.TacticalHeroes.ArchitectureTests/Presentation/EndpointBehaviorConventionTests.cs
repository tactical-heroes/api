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

    [Fact(DisplayName = "Mediator messages should be created by slice mappers when endpoint sends a message")]
    public async Task MediatorMessages_Should_BeCreatedBySliceMappers_When_EndpointSendsAMessage()
    {
        var analysis = await MediatorSourceDiscovery
            .GetAnalysisAsync();
        var violations = analysis.MediatorCalls
            .Where(call => !call.CoveredByAnalyzer && !call.UsesPresentationMapper)
            .Select(call =>
                $"{call.RelativePath}:{call.LineNumber}: "
                    + $"{call.EndpointTypeName}.{call.MethodName} must receive a "
                    + $"command or query created directly by a Presentation "
                    + $"Mapper.")
            .ToArray();

        Assert.NotEmpty(analysis.MediatorCalls);
        Assert.True(
            violations.Length == 0,
            $"Endpoint mediator usage violations:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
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

    private const string MapperSuffix = "Mapper";

    private const string MediatorTypeName =
        "PANiXiDA.Core.Application.Messaging.Mediator.IMediator";

    private const string PresentationAssemblySuffix = ".Presentation";

    private static readonly string[] s_mediatorMethodNames =
    [
        "QueryAsync",
        "SendAsync"
    ];

    private static readonly Lazy<Task<MediatorAnalysis>> s_analysis =
        new(CreateAnalysisAsync);

    internal static Task<MediatorAnalysis> GetAnalysisAsync()
    {
        return s_analysis.Value;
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

    private static async Task<MediatorAnalysis>
        CreateAnalysisAsync()
    {
        var documents = await ProductionSourceDocumentDiscovery
            .GetItemsAsync(GetDocumentAnalysisAsync);

        return new MediatorAnalysis(MediatorCalls:
            [
                .. documents
                    .SelectMany(document => document.MediatorCalls)
                    .OrderBy(
                        call => call.RelativePath,
                        StringComparer.Ordinal)
                    .ThenBy(call => call.Position)
            ]);
    }

    private static async Task<MediatorDocumentAnalysis[]>
        GetDocumentAnalysisAsync(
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

        var relativePath = Path.GetRelativePath(
            repositoryRoot,
            sourceFile);
        return
        [
            new MediatorDocumentAnalysis(
                MediatorCalls: GetMediatorCalls(
                    relativePath,
                    presentationAssemblyName,
                    semanticModel,
                    root,
                    isAuthored: HttpSourceCoverage.IsAuthoredSource(document, root)))
        ];
    }

    private static MediatorCallSource[] GetMediatorCalls(
        string relativePath,
        string presentationAssemblyName,
        SemanticModel semanticModel,
        SyntaxNode root,
        bool isAuthored)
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
                .Select(target => new MediatorCallSource(
                    RelativePath: relativePath,
                    LineNumber: GetLineNumber(target.Invocation),
                    Position: target.Invocation.SpanStart,
                    EndpointTypeName: target.Endpoint!.ToDisplayString(),
                    MethodName: target.Operation!.TargetMethod.Name,
                    CoveredByAnalyzer: isAuthored
                        && target.Operation.Arguments[0].Parameter?.Ordinal == 0
                        && HttpSourceCoverage.CoversEndpointMethod(target.Endpoint!, target.Invocation, semanticModel),
                    UsesPresentationMapper: IsPresentationMapperInvocation(
                        target.Operation.Arguments[0].Value,
                        presentationAssemblyName)))
        ];
    }

    private static bool IsPresentationMapperInvocation(
        IOperation operation,
        string presentationAssemblyName)
    {
        while (operation is IConversionOperation conversion)
        {
            operation = conversion.Operand;
        }

        return operation is IInvocationOperation mapperInvocation
            && mapperInvocation.TargetMethod.ContainingType.Name.EndsWith(
                MapperSuffix,
                StringComparison.Ordinal)
            && string.Equals(
                mapperInvocation.TargetMethod.ContainingAssembly.Name,
                presentationAssemblyName,
                StringComparison.Ordinal);
    }

    private static int GetLineNumber(SyntaxNode node)
    {
        return node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
    }
}

internal sealed record MediatorAnalysis(
    MediatorCallSource[] MediatorCalls);

internal sealed record MediatorDocumentAnalysis(
    MediatorCallSource[] MediatorCalls);

internal sealed record MediatorCallSource(
    string RelativePath,
    int LineNumber,
    int Position,
    string EndpointTypeName,
    string MethodName,
    bool CoveredByAnalyzer,
    bool UsesPresentationMapper);
