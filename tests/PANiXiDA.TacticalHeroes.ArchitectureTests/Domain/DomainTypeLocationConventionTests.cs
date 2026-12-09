using PANiXiDA.Core.Domain.Entities;
using PANiXiDA.Core.Domain.Identifiers;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Domain;

public sealed class DomainTypeLocationConventionTests
{
    private const string DomainAssemblySuffix = ".Domain";

    [Fact(DisplayName = "External strongly typed ids should have an owner in another module when declared")]
    public void ExternalStronglyTypedIds_Should_HaveAnOwnerInAnotherModule_When_Declared()
    {
        var domainTypes = ArchitectureDefinition.s_productionAssemblies
            .Where(assembly =>
                assembly.GetName().Name?.EndsWith(DomainAssemblySuffix, StringComparison.Ordinal) == true)
            .SelectMany(assembly => assembly.GetTypes())
            .ToArray();
        var owners = domainTypes
            .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(IEntity).IsAssignableFrom(type))
            .Select(
                type => new
                {
                    Type = type,
                    Identifier = InfrastructurePersistenceConvention.GetClosedGenericBaseType(type, typeof(Entity<>))
                        ?.GetGenericArguments()[0]
                })
            .Where(owner => owner.Identifier is not null)
            .ToArray();

        var violations = domainTypes
            .Where(type => !type.IsInterface && typeof(IStronglyTypedId).IsAssignableFrom(type))
            .Where(identifier => !owners.Any(owner =>
                owner.Identifier == identifier
                    || (owner.Type.Assembly != identifier.Assembly && owner.Type.Name + "Id" == identifier.Name)))
            .Select(identifier =>
                $"{identifier.FullName} must identify an aggregate root or entity in another Domain module.")
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }
}
