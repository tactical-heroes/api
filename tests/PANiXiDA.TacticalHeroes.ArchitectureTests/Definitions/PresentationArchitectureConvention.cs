using PANiXiDA.Core.Presentation.Http.Endpoints;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Definitions;

internal static class PresentationArchitectureConvention
{
    internal static Type[] GetConcretePresentationTypes(
        Func<Type, bool> predicate)
    {
        return GetPresentationTypes(type =>
            !type.IsAbstract
                && predicate(type));
    }

    internal static Type[] GetPresentationTypes(
        Func<Type, bool> predicate)
    {
        return
        [
            .. ArchitectureDefinition.s_modules
                .Select(module =>
                    ArchitectureDefinition.s_productionAssemblies.Single(
                        assembly => string.Equals(
                            assembly.GetName().Name,
                            module.PresentationAssemblyName,
                            StringComparison.Ordinal)))
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type =>
                    type is { IsClass: true }
                        && type.Namespace is not null
                        && type.Namespace.StartsWith(
                            type.Assembly.GetName().Name + ".",
                            StringComparison.Ordinal)
                        && predicate(type))
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
        ];
    }

    internal static Type[] GetEndpointGroups()
    {
        return GetConcretePresentationTypes(type =>
            typeof(IEndpointGroup).IsAssignableFrom(type));
    }

    internal static Type[] GetEndpoints()
    {
        return GetConcretePresentationTypes(type =>
            typeof(IEndpoint).IsAssignableFrom(type));
    }

    internal static Type GetEndpointGroup(Type endpoint)
    {
        var endpointContract = GetClosedGenericInterface(
            endpoint,
            typeof(IEndpoint<>))
            ?? throw new InvalidOperationException(
                $"{endpoint.FullName} must implement IEndpoint<TGroup>.");

        return endpointContract.GetGenericArguments()[0];
    }

    internal static Type? GetClosedGenericInterface(
        Type type,
        Type openGenericType)
    {
        return type
            .GetInterfaces()
            .Append(type)
            .FirstOrDefault(candidate =>
                candidate.IsGenericType
                    && candidate.GetGenericTypeDefinition() == openGenericType);
    }
}
