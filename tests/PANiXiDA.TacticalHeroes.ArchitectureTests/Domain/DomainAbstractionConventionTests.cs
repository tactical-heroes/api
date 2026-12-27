namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Domain;

public sealed class DomainAbstractionConventionTests
{
    [Fact(DisplayName = "Domain abstractions should reject concrete types when declared")]
    public void DomainAbstractions_Should_RejectConcreteTypes_When_Declared()
    {
        var concreteTypes = ArchitectureDefinition.s_productionAssemblies
            .Where(assembly => assembly.GetName().Name?.EndsWith(".Domain", StringComparison.Ordinal) == true)
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Namespace?.Split('.').Contains("Abstractions", StringComparer.Ordinal) == true)
            .Where(type => !type.IsInterface && !type.IsAbstract && !typeof(Delegate).IsAssignableFrom(type))
            .Select(type => type.FullName)
            .ToArray();

        Assert.True(
            concreteTypes.Length == 0,
            $"Concrete types were found in Domain Abstractions.{Environment.NewLine}"
                + string.Join(Environment.NewLine, concreteTypes));
    }
}
