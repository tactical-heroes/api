namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Presentation;

public sealed class EndpointVerticalSliceConventionTests
{
    [Fact(DisplayName = "Aggregate roots should have endpoint groups when declared")]
    public void AggregateRoots_Should_HaveEndpointGroups_When_Declared()
    {
        var endpointGroups = PresentationArchitectureConvention.GetEndpointGroups();
        var aggregates = ArchitectureDefinition.s_modules
            .SelectMany(module => InfrastructurePersistenceConvention.GetAggregateRootTypes(module)
                .Select(aggregate => new { Module = module, Aggregate = aggregate }))
            .ToArray();
        var violations = aggregates
            .Select(target =>
            {
                var feature = EnglishNamingConvention.Pluralize(target.Aggregate.Name);
                var expectedName = $"{target.Module.PresentationAssemblyName}.Features.{feature}.{feature}Endpoints";

                return endpointGroups.Count(group => group.FullName == expectedName) == 1
                    ? null
                    : $"{target.Aggregate.FullName} must have endpoint group '{expectedName}'.";
            })
            .OfType<string>()
            .ToArray();

        Assert.NotEmpty(aggregates);
        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact(DisplayName = "Endpoint groups should exist when Presentation is scanned")]
    public void EndpointGroups_Should_Exist_When_PresentationIsScanned()
    {
        var endpointGroups = PresentationArchitectureConvention.GetEndpointGroups();

        Assert.NotEmpty(endpointGroups);
    }

    [Fact(DisplayName = "Endpoints should reside in feature slices under their generic groups when declared")]
    public void Endpoints_Should_ResideInFeatureSlicesUnderTheirGenericGroups_When_Declared()
    {
        var endpoints = PresentationArchitectureConvention.GetEndpoints();
        var violations = endpoints
            .SelectMany(GetEndpointLocationViolations)
            .ToArray();

        Assert.NotEmpty(endpoints);
        Assert.True(
            violations.Length == 0,
            $"Endpoint vertical slice violations:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    private static IEnumerable<string> GetEndpointLocationViolations(
        Type endpoint)
    {
        var endpointGroup =
            PresentationArchitectureConvention.GetEndpointGroup(endpoint);
        var endpointNamespace = endpoint.Namespace
            ?? throw new InvalidOperationException(
                $"Endpoint '{endpoint.FullName}' does not have a namespace.");
        var groupNamespace = endpointGroup.Namespace
            ?? throw new InvalidOperationException(
                $"Endpoint group '{endpointGroup.FullName}' does not have a "
                    + $"namespace.");
        var expectedNamespacePrefix = groupNamespace + ".";

        if (!endpointNamespace.StartsWith(
            expectedNamespacePrefix,
            StringComparison.Ordinal))
        {
            return
            [
                $"{endpoint.FullName} must reside in a feature folder "
                    + $"below its generic endpoint group "
                    + $"'{endpointGroup.FullName}'."
            ];
        }

        var relativeFeatureSegments =
            endpointNamespace[expectedNamespacePrefix.Length..]
                .Split(
                    '.',
                    StringSplitOptions.RemoveEmptyEntries);

        if (relativeFeatureSegments is not ["Read" or "Write", _, ..])
        {
            return
            [
                $"{endpoint.FullName} must reside in a concrete use case "
                    + $"folder below '{groupNamespace}.Read' or '{groupNamespace}.Write'."
            ];
        }

        var groupRelativeNamespace =
            PresentationArchitectureConvention
                .GetRelativeNamespace(endpointGroup)
                .Split(
                    '.',
                    StringSplitOptions.RemoveEmptyEntries);

        return PresentationArchitectureConvention.GetLocationViolations(
            endpoint,
            [
                .. groupRelativeNamespace,
                .. relativeFeatureSegments
            ]);
    }
}
