using System.Reflection;
using System.Text.RegularExpressions;

using PANiXiDA.Core.Presentation.Http.Endpoints;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Presentation;

public sealed partial class EndpointMetadataConventionTests
{
    private static readonly string[] s_endpointGroupMetadataPropertyNames =
    [
        "ApiVersion",
        "Name",
        "Route"
    ];

    [Fact(DisplayName = "Endpoint metadata should follow HTTP naming conventions when endpoint is declared")]
    public async Task EndpointMetadata_Should_FollowNamingConventions_When_EndpointIsDeclared()
    {
        var coverage = await HttpSourceCoverage.GetAsync();
        var metadataTypes = ArchitectureDefinition.s_productionAssemblies
            .Where(assembly => assembly.GetName().Name?.EndsWith(
                ".Presentation",
                StringComparison.Ordinal) == true)
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .Select(
                type => new
                {
                    Type = type,
                    IsEndpoint = typeof(IEndpoint).IsAssignableFrom(type),
                    IsEndpointGroup = typeof(IEndpointGroup).IsAssignableFrom(type)
                })
            .Where(metadata => metadata.IsEndpoint || metadata.IsEndpointGroup)
            .OrderBy(metadata => metadata.Type.FullName, StringComparer.Ordinal)
            .ToArray();

        var violations = new List<string>();

        foreach (var metadata in metadataTypes)
        {
            var instance = Activator.CreateInstance(metadata.Type, nonPublic: true)
                ?? throw new InvalidOperationException($"Could not create '{metadata.Type.FullName}'.");
            var contract = metadata.IsEndpoint ? typeof(IEndpoint) : typeof(IEndpointGroup);
            Check(nameof(IEndpoint.Route), IsValidRoute, "lowercase English kebab-case");
            Check(nameof(IEndpoint.Name), NamePattern().IsMatch, "one English PascalCase identifier");
            if (metadata.IsEndpoint)
            {
                Check(nameof(IEndpoint.Summary), SummaryPattern().IsMatch, "English sentence case with single spaces");
            }

            void Check(string property, Func<string, bool> isValid, string expected)
            {
                if (coverage.CoversProperty(metadata.Type, contract, property, constant: true))
                {
                    return;
                }

                var value = GetMetadata(instance, property);
                if (!isValid(value))
                {
                    violations.Add($"{metadata.Type.FullName}.{property} must use {expected}: '{value}'.");
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            string.Join(Environment.NewLine, violations));
    }

    [Fact(DisplayName = "Endpoint group metadata properties should be get only when group is declared")]
    public async Task EndpointGroupMetadataProperties_Should_BeGetOnly_When_GroupIsDeclared()
    {
        var coverage = await HttpSourceCoverage.GetAsync();
        var endpointGroups =
            PresentationArchitectureConvention.GetEndpointGroups();
        var violations = endpointGroups
            .SelectMany(endpointGroup =>
                s_endpointGroupMetadataPropertyNames
                    .Where(propertyName => !coverage.CoversProperty(
                        endpointGroup,
                        typeof(IEndpointGroup),
                        propertyName))
                    .Select(
                        propertyName => new
                            {
                                EndpointGroup = endpointGroup,
                                Property = endpointGroup.GetProperty(
                                    propertyName,
                                    BindingFlags.Instance | BindingFlags.Public),
                                PropertyName = propertyName
                            }))
            .Where(candidate =>
                candidate.Property is null
                    || !candidate.Property.CanRead
                    || candidate.Property.SetMethod is not null)
            .Select(candidate =>
                $"{candidate.EndpointGroup.FullName}."
                    + $"{candidate.PropertyName} must be a get-only public "
                    + $"property.")
            .ToArray();

        Assert.NotEmpty(endpointGroups);
        Assert.True(
            violations.Length == 0,
            $"Endpoint group metadata mutability violations:"
                + $"{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    [GeneratedRegex(
        "^[a-z][a-z0-9]*(?:-[a-z0-9]+)*$",
        RegexOptions.CultureInvariant)]
    private static partial Regex RouteSegmentPattern();

    [GeneratedRegex(
        "^\\{[a-z][a-z0-9]*(?::[a-z][a-z0-9]*)?\\}$",
        RegexOptions.CultureInvariant)]
    private static partial Regex RouteParameterPattern();

    [GeneratedRegex(
        "^[A-Z][A-Za-z0-9]*$",
        RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();

    [GeneratedRegex(
        "^[A-Z][A-Za-z0-9]*(?: [A-Za-z0-9]+)*$",
        RegexOptions.CultureInvariant)]
    private static partial Regex SummaryPattern();

    private static string GetMetadata(object instance, string propertyName)
    {
        var property = instance.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public);

        return property?.GetValue(instance) as string ?? string.Empty;
    }

    private static bool IsValidRoute(string route)
    {
        if (string.IsNullOrWhiteSpace(route))
        {
            return false;
        }

        return route
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .All(segment =>
                RouteSegmentPattern().IsMatch(segment)
                    || RouteParameterPattern().IsMatch(segment));
    }
}
