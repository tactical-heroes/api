using System.Reflection;

using FluentValidation;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.MSBuild;

using PANiXiDA.Core.Application.Messaging.Mediator.Contracts;
using PANiXiDA.Core.Application.Messaging.Mediator.Handlers;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Application;

public sealed class ApplicationVerticalSliceConventionTests
{
    private const string AbstractionsNamespaceSegment = "Abstractions";
    private const string ApplicationAssemblySuffix = ".Application";
    private const string CommandSuffix = "Command";
    private const string DomainAssemblySuffix = ".Domain";
    private const string HandlerSuffix = "Handler";
    private const string QuerySuffix = "Query";
    private const string SourceDirectoryName = "src";
    private const string ValidatorSuffix = "Validator";

    private static readonly string[] s_generatedFileSuffixes = [".g", ".g.i", ".designer", ".generated"];

    private static readonly Type[] s_handlerInterfaceDefinitions =
    [
        typeof(ICommandHandler<,>),
        typeof(IQueryHandler<,>)
    ];

    private static readonly Type[] s_requestInterfaceDefinitions =
    [
        typeof(ICommand<>),
        typeof(IQuery<>)
    ];

    [Fact(
        DisplayName = "Parts should follow role suffixes when abstract or open types or other modules are involved")]
    public void UseCaseParticipants_Should_FollowRoleSuffixes_When_AbstractOrOpenTypesOrOtherModulesAreInvolved()
    {
        var useCases = GetApplicationUseCases();
        var applicationTypes = GetApplicationTypes();
        var violations = useCases
            .Where(useCase => HasAbstractOpenOrExternalTypes(useCase.RequestType, applicationTypes))
            .SelectMany(useCase => GetUseCaseRoleSuffixViolations(
                useCase,
                applicationTypes))
            .ToArray();

        Assert.NotEmpty(useCases);
        Assert.True(
            violations.Length == 0,
            $"Application use case role suffix violations:"
                + $"{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    [Fact(
        DisplayName = "Use case parts should share a folder when abstract or open types or other modules are involved")]
    public void UseCaseParts_Should_ShareOneFeatureFolder_When_AbstractOrOpenTypesOrOtherModulesAreInvolved()
    {
        var repositoryRoot = FindRepositoryRoot();
        var useCases = GetApplicationUseCases();
        var applicationTypes = GetApplicationTypes();
        var violations = useCases
            .Where(useCase => HasAbstractOpenOrExternalTypes(useCase.RequestType, applicationTypes))
            .SelectMany(useCase => GetUseCaseColocationViolations(
                repositoryRoot,
                useCase,
                applicationTypes))
            .ToArray();

        Assert.NotEmpty(useCases);
        Assert.True(
            violations.Length == 0,
            $"Application use case colocation violations:"
                + $"{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    [Fact(DisplayName = "Abstractions should match physical source files when declared in domain or application")]
    public async Task Abstractions_Should_MatchPhysicalSourceFiles_When_DeclaredInDomainOrApplication()
    {
        var repositoryRoot = FindRepositoryRoot();
        var abstractionTypes = ArchitectureDefinition.s_productionAssemblies
            .Where(assembly =>
                IsLayerAssembly(assembly, DomainAssemblySuffix)
                    || IsLayerAssembly(assembly, ApplicationAssemblySuffix))
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => HasNamespaceSegment(
                type,
                AbstractionsNamespaceSegment))
            .ToArray();
        var expectedFiles = abstractionTypes.ToDictionary(
            type => type,
            type => GetExpectedSourceFilePath(repositoryRoot, GetModule(type), type));
        var unmatchedFiles = GetAbstractionSourceFiles(repositoryRoot)
            .Except(expectedFiles.Values, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var domainFiles = expectedFiles
            .Where(entry => IsLayerAssembly(entry.Key.Assembly, DomainAssemblySuffix))
            .ToArray();
        var concreteDomainFiles = domainFiles
            .Where(entry =>
                !entry.Key.IsInterface
                    && !entry.Key.IsAbstract
                    && !typeof(Delegate).IsAssignableFrom(entry.Key))
            .ToArray();
        var violations = domainFiles
            .Where(entry => !File.Exists(entry.Value))
            .Select(entry => $"{entry.Key.FullName} must have a matching physical source file.")
            .ToList();

        if (unmatchedFiles.Length > 0 || concreteDomainFiles.Length > 0)
        {
            var configuration = GetType().Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
            using var workspace = MSBuildWorkspace.Create(new Dictionary<string, string>
            {
                ["Configuration"] = configuration
            });
            var solutionPath = Directory.EnumerateFiles(repositoryRoot, "*.slnx").Single();
            var cancellationToken = TestContext.Current.CancellationToken;
            var solution = await workspace.OpenSolutionAsync(solutionPath, cancellationToken: cancellationToken);

            foreach (var file in unmatchedFiles)
            {
                if (!await HasAnalyzedSourceAsync(solution, file, null, cancellationToken))
                {
                    violations.Add(
                        $"'{Path.GetRelativePath(repositoryRoot, file)}' has no matching compiled abstraction.");
                }
            }

            foreach (var (type, file) in concreteDomainFiles)
            {
                if (!await HasAnalyzedSourceAsync(solution, file, type.FullName, cancellationToken))
                {
                    violations.Add($"{type.FullName} is concrete and must not be declared in Abstractions.");
                }
            }
        }

        Assert.NotEmpty(abstractionTypes);
        Assert.True(
            violations.Count == 0,
            $"Abstractions namespace violations:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    private static async Task<bool> HasAnalyzedSourceAsync(
        Solution solution,
        string file,
        string? metadataName,
        CancellationToken cancellationToken)
    {
        foreach (var id in solution.GetDocumentIdsWithFilePath(file))
        {
            var document = solution.GetDocument(id)!;
            var project = document.Project;
            if (project.FilePath is not { } projectFile
                || project.AssemblyName is not { } assemblyName
                || (!assemblyName.EndsWith(DomainAssemblySuffix, StringComparison.Ordinal)
                    && !assemblyName.EndsWith(ApplicationAssemblySuffix, StringComparison.Ordinal)))
            {
                continue;
            }

            var projectRelativeFile = Path.GetRelativePath(Path.GetDirectoryName(projectFile)!, file);
            if (projectRelativeFile.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || Path.IsPathRooted(projectRelativeFile)
                || HasPathSegment(projectRelativeFile, "bin")
                || HasPathSegment(projectRelativeFile, "obj"))
            {
                continue;
            }

            var tree = await document.GetSyntaxTreeAsync(cancellationToken);
            if (tree is null || IsGeneratedSource(project, tree, cancellationToken))
            {
                continue;
            }

            if (metadataName is null)
            {
                return true;
            }

            var model = await document.GetSemanticModelAsync(cancellationToken);
            var type = model?.Compilation.Assembly.GetTypeByMetadataName(metadataName);
            if (type?.DeclaringSyntaxReferences.Any(reference => reference.SyntaxTree == tree) == true)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsGeneratedSource(Project project, SyntaxTree tree, CancellationToken cancellationToken)
    {
        var options = project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree);
        if (options.TryGetValue("generated_code", out var value) && bool.TryParse(value, out var generated))
        {
            return generated;
        }

        var fileName = Path.GetFileNameWithoutExtension(tree.FilePath);
        if (fileName.StartsWith("TemporaryGeneratedFile_", StringComparison.OrdinalIgnoreCase)
            || s_generatedFileSuffixes.Any(suffix => fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return tree.GetRoot(cancellationToken).GetLeadingTrivia().Any(trivia =>
            (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                && (trivia.ToString().Contains("<auto-generated", StringComparison.Ordinal)
                    || trivia.ToString().Contains("<autogenerated", StringComparison.Ordinal)));
    }

    private static List<string> GetUseCaseRoleSuffixViolations(
        ApplicationUseCase useCase,
        IReadOnlyCollection<Type> applicationTypes)
    {
        var violations = new List<string>();

        violations.AddRange(applicationTypes
            .Where(type => GetHandlerRequestTypes(type)
                .Contains(useCase.RequestType))
            .Where(type => !type.Name.EndsWith(
                HandlerSuffix,
                StringComparison.Ordinal))
            .Select(type =>
                $"{type.FullName} must end with '{HandlerSuffix}'."));
        violations.AddRange(applicationTypes
            .Where(type => GetValidatedTypes(type)
                .Contains(useCase.RequestType))
            .Where(type => !type.Name.EndsWith(
                ValidatorSuffix,
                StringComparison.Ordinal))
            .Select(type =>
                $"{type.FullName} must end with '{ValidatorSuffix}'."));

        return violations;
    }

    private static List<string> GetUseCaseColocationViolations(
        string repositoryRoot,
        ApplicationUseCase useCase,
        IReadOnlyCollection<Type> applicationTypes)
    {
        var handlers = applicationTypes
            .Where(type => GetHandlerRequestTypes(type)
                .Contains(useCase.RequestType))
            .ToArray();
        var validators = applicationTypes
            .Where(type => GetValidatedTypes(type)
                .Contains(useCase.RequestType))
            .ToArray();
        var violations = new List<string>();

        if (handlers.Length != 1)
        {
            violations.Add(
                $"{useCase.RequestType.FullName} must have exactly one "
                    + $"handler, found: {FormatTypes(handlers)}.");
        }

        if (validators.Length != 1)
        {
            violations.Add(
                $"{useCase.RequestType.FullName} must have exactly one "
                    + $"validator, found: {FormatTypes(validators)}.");
        }

        var requestSuffix = GetRequestSuffix(useCase.RequestType);
        var requestStem =
            useCase.RequestType.Name[..^requestSuffix.Length];
        var expectedHandlerName = requestStem + HandlerSuffix;
        var expectedValidatorName =
            useCase.RequestType.Name + ValidatorSuffix;

        violations.AddRange(handlers
            .Where(handler =>
                !string.Equals(
                    handler.Name,
                    expectedHandlerName,
                    StringComparison.Ordinal)
                    || !string.Equals(
                        handler.Namespace,
                        useCase.RequestType.Namespace,
                        StringComparison.Ordinal))
            .Select(handler =>
                $"{handler.FullName} must be named '{expectedHandlerName}' "
                    + $"and share namespace '{useCase.RequestType.Namespace}' with "
                    + $"{useCase.RequestType.Name}."));
        violations.AddRange(validators
            .Where(validator =>
                !string.Equals(
                    validator.Name,
                    expectedValidatorName,
                    StringComparison.Ordinal)
                    || !string.Equals(
                        validator.Namespace,
                        useCase.RequestType.Namespace,
                        StringComparison.Ordinal))
            .Select(validator =>
                $"{validator.FullName} must be named "
                    + $"'{expectedValidatorName}' and share namespace "
                    + $"'{useCase.RequestType.Namespace}' with "
                    + $"{useCase.RequestType.Name}."));

        var colocatedTypes = handlers
            .Concat(validators)
            .Append(useCase.RequestType)
            .ToArray();
        violations.AddRange(colocatedTypes
            .Where(type => !File.Exists(GetExpectedSourceFilePath(
                repositoryRoot,
                useCase.Module,
                type)))
            .Select(type =>
                $"{type.FullName} must have a matching source file in its "
                    + $"Application feature folder."));

        return violations;
    }

    private static bool HasAbstractOpenOrExternalTypes(Type request, IReadOnlyCollection<Type> applicationTypes)
    {
        return request.IsAbstract
            || request.ContainsGenericParameters
            || applicationTypes.Any(type =>
                (type.IsAbstract || type.ContainsGenericParameters || type.Assembly != request.Assembly)
                    && (GetHandlerRequestTypes(type).Contains(request)
                        || GetValidatedTypes(type).Contains(request)));
    }

    private static ApplicationUseCase[] GetApplicationUseCases()
    {
        return
        [
            .. ArchitectureDefinition.s_modules
                .SelectMany(module =>
                {
                    var applicationAssembly =
                        ArchitectureDefinition.s_productionAssemblies.Single(
                            assembly => string.Equals(
                                assembly.GetName().Name,
                                module.ApplicationAssemblyName,
                                StringComparison.Ordinal));

                    return applicationAssembly
                        .GetTypes()
                        .Where(IsRequestType)
                        .Select(requestType => new ApplicationUseCase(module, requestType));
                })
                .OrderBy(
                    useCase => useCase.RequestType.FullName,
                    StringComparer.Ordinal)
        ];
    }

    private static Type[] GetApplicationTypes()
    {
        var productionAssemblies = ArchitectureDefinition.s_productionAssemblies
            .ToDictionary(
                assembly => assembly.GetName().Name
                    ?? throw new InvalidOperationException(
                        $"Could not determine assembly name for "
                            + $"'{assembly.FullName}'."),
                StringComparer.Ordinal);

        return
        [
            .. ArchitectureDefinition.s_modules
                .SelectMany(module => productionAssemblies[
                    module.ApplicationAssemblyName]
                    .GetTypes()
                    .Where(type => type.Namespace is not null))
        ];
    }

    private static Type[] GetHandlerRequestTypes(Type type)
    {
        return
        [
            .. type.GetInterfaces()
                .Where(candidate =>
                    candidate.IsGenericType
                        && s_handlerInterfaceDefinitions.Contains(
                            candidate.GetGenericTypeDefinition()))
                .Select(candidate => candidate.GetGenericArguments()[0])
        ];
    }

    private static Type[] GetValidatedTypes(Type type)
    {
        for (var currentType = type;
             currentType is not null;
             currentType = currentType.BaseType)
        {
            if (currentType.IsGenericType
                && currentType.GetGenericTypeDefinition()
                == typeof(AbstractValidator<>))
            {
                return [currentType.GetGenericArguments()[0]];
            }
        }

        return [];
    }

    private static bool IsRequestType(Type type)
    {
        return type.GetInterfaces().Any(candidate =>
            candidate.IsGenericType
                && s_requestInterfaceDefinitions.Contains(
                    candidate.GetGenericTypeDefinition()));
    }

    private static string GetRequestSuffix(Type requestType)
    {
        return requestType.GetInterfaces().Any(candidate =>
            candidate.IsGenericType
                && candidate.GetGenericTypeDefinition() == typeof(ICommand<>))
            ? CommandSuffix
            : QuerySuffix;
    }

    private static bool HasNamespaceSegment(
        Type type,
        string namespaceSegment)
    {
        return type.Namespace?
            .Split('.')
            .Contains(namespaceSegment, StringComparer.Ordinal) == true;
    }

    private static bool IsLayerAssembly(
        Assembly assembly,
        string layerSuffix)
    {
        return assembly.GetName().Name?.EndsWith(
            layerSuffix,
            StringComparison.Ordinal) == true;
    }

    private static string GetExpectedSourceFilePath(
        string repositoryRoot,
        ModuleArchitecture module,
        Type type)
    {
        var assemblyName = type.Assembly.GetName().Name
            ?? throw new InvalidOperationException(
                $"Could not determine assembly for '{type.FullName}'.");
        var moduleDirectoryName =
            module.Name[(module.Name.LastIndexOf('.') + 1)..];
        var relativeNamespace = GetRelativeNamespace(
            type,
            assemblyName);

        return Path.Combine(
            repositoryRoot,
            SourceDirectoryName,
            ArchitectureDefinition.ModulesDirectoryName,
            moduleDirectoryName,
            assemblyName,
            relativeNamespace.Replace(
                '.',
                Path.DirectorySeparatorChar),
            $"{type.Name.Split('`')[0]}.cs");
    }

    private static string[] GetAbstractionSourceFiles(
        string repositoryRoot)
    {
        return
        [
            .. ArchitectureDefinition.s_modules
                .SelectMany(module => new[]
                    {
                        module.DomainAssemblyName,
                        module.ApplicationAssemblyName
                    }
                    .SelectMany(assemblyName =>
                    {
                        var moduleDirectoryName =
                            module.Name[(module.Name.LastIndexOf('.') + 1)..];
                        var projectDirectory = Path.Combine(
                            repositoryRoot,
                            SourceDirectoryName,
                            ArchitectureDefinition.ModulesDirectoryName,
                            moduleDirectoryName,
                            assemblyName);

                        return Directory
                            .EnumerateFiles(
                                projectDirectory,
                                "*.cs",
                                SearchOption.AllDirectories)
                            .Where(path =>
                                HasPathSegment(
                                    path,
                                    AbstractionsNamespaceSegment)
                                    && !HasPathSegment(path, "bin")
                                    && !HasPathSegment(path, "obj"));
                    }))
                .Order(StringComparer.OrdinalIgnoreCase)
        ];
    }

    private static ModuleArchitecture GetModule(Type type)
    {
        var assemblyName = type.Assembly.GetName().Name
            ?? throw new InvalidOperationException(
                $"Could not determine assembly for '{type.FullName}'.");

        return ArchitectureDefinition.s_modules.Single(module =>
            string.Equals(
                module.DomainAssemblyName,
                assemblyName,
                StringComparison.Ordinal)
                || string.Equals(
                    module.ApplicationAssemblyName,
                    assemblyName,
                    StringComparison.Ordinal));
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

    private static string GetRelativeNamespace(
        Type type,
        string assemblyName)
    {
        var typeNamespace = type.Namespace
            ?? throw new InvalidOperationException(
                $"Type '{type.FullName}' does not have a namespace.");
        var namespacePrefix = assemblyName + ".";

        if (!typeNamespace.StartsWith(
            namespacePrefix,
            StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Type '{type.FullName}' namespace must start with "
                    + $"'{namespacePrefix}'.");
        }

        return typeNamespace[namespacePrefix.Length..];
    }

    private static string FormatTypes(
        Type[] types)
    {
        return types.Length == 0
            ? "<none>"
            : string.Join(
                ", ",
                types
                    .Select(type => type.FullName)
                    .Order(StringComparer.Ordinal));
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

    private sealed record ApplicationUseCase(
        ModuleArchitecture Module,
        Type RequestType);
}
