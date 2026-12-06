using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Reflection;

using PANiXiDA.Core.Domain.DomainEvents;
using PANiXiDA.Core.Domain.Entities;
using PANiXiDA.Core.Domain.Enumerations;
using PANiXiDA.Core.Domain.ValueObjects;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Domain;

public sealed class DomainEncapsulationConventionTests
{
    private const string DomainAssemblySuffix = ".Domain";

    [Theory(
        DisplayName = "Domain events should require immutable collections and elements when collections are declared")]
    [InlineData(typeof(int[]), false)]
    [InlineData(typeof(List<int>), false)]
    [InlineData(typeof(Dictionary<int, string>), false)]
    [InlineData(typeof(HashSet<int>), false)]
    [InlineData(typeof(Queue<int>), false)]
    [InlineData(typeof(Stack<int>), false)]
    [InlineData(typeof(IEnumerable<int>), false)]
    [InlineData(typeof(IReadOnlyCollection<int>), false)]
    [InlineData(typeof(IReadOnlyDictionary<int, string>), false)]
    [InlineData(typeof(IImmutableList<int>), false)]
    [InlineData(typeof(ReadOnlyCollection<int>), false)]
    [InlineData(typeof(ReadOnlyDictionary<int, string>), false)]
    [InlineData(typeof(ReadOnlySet<int>), false)]
    [InlineData(typeof(ImmutableArray<int>.Builder), false)]
    [InlineData(typeof(ImmutableList<int>.Builder), false)]
    [InlineData(typeof(ImmutableDictionary<int, string>.Builder), false)]
    [InlineData(typeof(ImmutableArray<MutableCollectionElement>), false)]
    [InlineData(typeof(ImmutableList<MutableCollectionElement>), false)]
    [InlineData(typeof(ImmutableDictionary<MutableCollectionElement, string>), false)]
    [InlineData(typeof(ImmutableDictionary<string, MutableCollectionElement>), false)]
    [InlineData(typeof(FrozenSet<MutableCollectionElement>), false)]
    [InlineData(typeof(FrozenDictionary<string, MutableCollectionElement>), false)]
    [InlineData(typeof(ImmutableArray<ImmutableList<MutableCollectionElement>>), false)]
    [InlineData(typeof(ImmutableArray<object>), false)]
    [InlineData(typeof(ImmutableArray<List<int>>), false)]
    [InlineData(typeof(Memory<int>), false)]
    [InlineData(typeof(ReadOnlyMemory<int>), false)]
    [InlineData(typeof(ImmutableArray<int>), true)]
    [InlineData(typeof(ImmutableList<int>), true)]
    [InlineData(typeof(ImmutableHashSet<int>), true)]
    [InlineData(typeof(ImmutableSortedSet<int>), true)]
    [InlineData(typeof(ImmutableDictionary<int, string>), true)]
    [InlineData(typeof(ImmutableSortedDictionary<int, string>), true)]
    [InlineData(typeof(ImmutableQueue<int>), true)]
    [InlineData(typeof(ImmutableStack<int>), true)]
    [InlineData(typeof(FrozenSet<int>), true)]
    [InlineData(typeof(FrozenDictionary<int, string>), true)]
    [InlineData(typeof(ImmutableArray<ImmutableCollectionElement>), true)]
    [InlineData(typeof(ImmutableArray<ImmutableArray<int>>), true)]
    [InlineData(typeof(ImmutableDictionary<string, ImmutableArray<ImmutableCollectionElement>>), true)]
    public void DomainEvents_Should_RequireImmutableCollectionsAndElements_When_CollectionsAreDeclared(
        Type collectionType,
        bool expected)
    {
        var eventType = typeof(CollectionDomainEvent<>).MakeGenericType(collectionType);

        var violations = DomainImmutableStateConvention.GetViolations(eventType).ToArray();

        Assert.Equal(expected, violations.Length == 0);
    }

    [Theory(DisplayName = "Immutable state should validate fields recursively when state shape varies")]
    [InlineData(typeof(PublicSetterState), false)]
    [InlineData(typeof(PrivateSetterState), false)]
    [InlineData(typeof(PublicFieldState), false)]
    [InlineData(typeof(ReadOnlyMutableFieldState), false)]
    [InlineData(typeof(InheritedPrivateFieldState), false)]
    [InlineData(typeof(MutableStructState), false)]
    [InlineData(typeof(RecursiveMutableState), false)]
    [InlineData(typeof(BorrowedReferenceState), false)]
    [InlineData(typeof(ReadOnlyFieldState), true)]
    [InlineData(typeof(PublicInitState), true)]
    [InlineData(typeof(ReadOnlyStructState), true)]
    [InlineData(typeof(ReadOnlyReferenceState), true)]
    [InlineData(typeof(RecursiveImmutableState), true)]
    [InlineData(typeof(int?), true)]
    public void ImmutableState_Should_ValidateFieldsRecursively_When_StateShapeVaries(Type type, bool expected)
    {
        var violations = DomainImmutableStateConvention.GetViolations(type).ToArray();

        Assert.Equal(expected, violations.Length == 0);
    }

    [Fact(DisplayName = "Domain objects should declare only private constructors when analyzed only by reflection")]
    public async Task DomainObjects_Should_DeclareOnlyPrivateConstructors_When_AnalyzedOnlyByReflection()
    {
        var domainObjects = GetDomainTypes()
            .Where(type =>
                type is { IsClass: true, IsAbstract: false }
                    && (typeof(IEntity).IsAssignableFrom(type)
                        || typeof(ValueObject).IsAssignableFrom(type)
                        || InfrastructurePersistenceConvention.GetClosedGenericBaseType(
                            type,
                            typeof(Enumeration<>)) is not null))
            .ToArray();
        var typesWithoutAuthoredDeclarations =
            await DomainSourceDeclarations.GetTypesWithoutAuthoredDeclarationsAsync(domainObjects);
        var violations = typesWithoutAuthoredDeclarations
            .SelectMany(type => type
                .GetConstructors(
                    BindingFlags.Instance
                        | BindingFlags.Public
                        | BindingFlags.NonPublic
                        | BindingFlags.DeclaredOnly)
                .Where(constructor => !constructor.IsPrivate)
                .Select(constructor =>
                    $"{type.FullName} declares non-private constructor "
                        + $"'{constructor}' and must expose creation through a "
                        + $"factory method instead."))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(domainObjects);
        Assert.True(
            violations.Length == 0,
            $"Non-private Domain object constructors:{Environment.NewLine}"
                + string.Join(Environment.NewLine, violations));
    }

    private static IEnumerable<Type> GetDomainTypes()
    {
        return ArchitectureDefinition.s_productionAssemblies
            .Where(assembly => assembly.GetName().Name?.EndsWith(
                DomainAssemblySuffix,
                StringComparison.Ordinal) == true)
            .SelectMany(assembly => assembly.GetTypes());
    }

    private static class MutableStaticState
    {
        public static readonly int[] Values = [1, 2];
    }

    private sealed record CollectionDomainEvent<T>(T Items) : DomainEvent;

    private sealed class PublicSetterState
    {
        public int Value { get; set; }
    }

    private sealed class PublicInitState
    {
        public int Value { get; init; }
    }

    private sealed class PublicFieldState
    {
        public int Value = 1;
    }

    private sealed class PrivateSetterState
    {
        public int Value { get; private set; }
    }

    private sealed class ReadOnlyFieldState
    {
        public readonly int Value = 1;
    }

    private sealed class ReadOnlyReferenceState
    {
        private readonly int _value = 1;

        public ref readonly int Value => ref _value;
    }

    private sealed class BorrowedReferenceState
    {
        private readonly int _index = 1;

        public ref int Value => ref MutableStaticState.Values[_index];
    }

    private sealed class ReadOnlyMutableFieldState
    {
        public readonly MutableCollectionElement Value = new();
    }

    private abstract class PrivateFieldStateBase
    {
        private int _value;

        public int Value => ++_value;
    }

    private sealed class InheritedPrivateFieldState : PrivateFieldStateBase;

    private struct MutableStructState
    {
        public int Value { get; set; }
    }

    private readonly record struct ReadOnlyStructState(int Value);

    private sealed record RecursiveImmutableState
    {
        public RecursiveImmutableState? Next { get; init; }
    }

    private sealed record RecursiveMutableState
    {
        public RecursiveMutableState? Next { get; init; }
        public int Value { get; set; }
    }

    private sealed record ImmutableCollectionElement(int Value);

    private sealed class MutableCollectionElement
    {
        public int Value { get; set; }
    }
}
