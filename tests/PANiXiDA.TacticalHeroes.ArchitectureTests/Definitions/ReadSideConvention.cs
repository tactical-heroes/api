using PANiXiDA.Core.Application.Querying;
using PANiXiDA.Core.Application.Querying.Cursor;
using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.ResultPattern;

namespace PANiXiDA.TacticalHeroes.ArchitectureTests.Definitions;

internal static class ReadSideConvention
{
    internal static bool IsReadModelResult(Type type)
    {
        return IsReadModelResult(type, new HashSet<Type>());
    }

    private static bool IsReadModelResult(Type type, ISet<Type> visitedTypes)
    {
        if (!visitedTypes.Add(type))
        {
            return false;
        }

        if (typeof(IReadModel).IsAssignableFrom(type))
        {
            return true;
        }

        var elementType = type.GetElementType() ?? GetCollectionElementType(type);

        if (elementType is not null)
        {
            return IsReadModelResult(elementType, visitedTypes);
        }

        return type.IsGenericType
            && IsSupportedResultWrapper(type.GetGenericTypeDefinition())
            && IsReadModelResult(type.GetGenericArguments()[0], visitedTypes);
    }

    private static Type? GetCollectionElementType(Type type)
    {
        return type
            .GetInterfaces()
            .Append(type)
            .Where(candidate => candidate.IsGenericType)
            .FirstOrDefault(candidate =>
                candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            ?.GetGenericArguments()[0];
    }

    private static bool IsSupportedResultWrapper(
        Type genericTypeDefinition)
    {
        return genericTypeDefinition == typeof(Task<>)
            || genericTypeDefinition == typeof(ValueTask<>)
            || genericTypeDefinition == typeof(Result<>)
            || genericTypeDefinition == typeof(PaginationResult<>)
            || genericTypeDefinition == typeof(CursorPaginationResult<>);
    }
}
