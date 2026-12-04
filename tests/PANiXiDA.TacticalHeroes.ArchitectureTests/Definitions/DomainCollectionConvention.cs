using System.Collections.Frozen;
using System.Collections.Immutable;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Definitions;

internal static class DomainCollectionConvention
{
    private static readonly Type[] s_collectionViewTypes =
    [
        typeof(Span<>),
        typeof(ReadOnlySpan<>),
        typeof(Memory<>),
        typeof(ReadOnlyMemory<>)
    ];

    private static readonly Type[] s_immutableCollectionTypes =
    [
        typeof(ImmutableArray<>),
        typeof(ImmutableList<>),
        typeof(ImmutableHashSet<>),
        typeof(ImmutableSortedSet<>),
        typeof(ImmutableDictionary<,>),
        typeof(ImmutableSortedDictionary<,>),
        typeof(ImmutableQueue<>),
        typeof(ImmutableStack<>),
        typeof(FrozenSet<>),
        typeof(FrozenDictionary<,>)
    ];

    internal static bool IsImmutableCollectionType(Type type)
    {
        return type.IsGenericType
            && s_immutableCollectionTypes.Contains(type.GetGenericTypeDefinition());
    }

    internal static bool IsCollectionType(Type type)
    {
        return type != typeof(string)
            && (typeof(System.Collections.IEnumerable).IsAssignableFrom(type)
                || type.IsGenericType && s_collectionViewTypes.Contains(type.GetGenericTypeDefinition()));
    }
}
