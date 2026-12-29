using System.Collections.Immutable;
using System.Reflection;
using PANiXiDA.Core.Application.Querying;
using PANiXiDA.Core.Application.Querying.Pagination;

namespace PANiXiDA.Core.ArchitectureTests.Application.Discovery;

internal static class QueryResults
{
    internal static Type[] ReadModels(Type query)
    {
        return [.. QueryTypes.Contracts(query)
            .SelectMany(contract => Models(contract.GetGenericArguments()[0], ImmutableHashSet<Type>.Empty))
            .Distinct()];
    }

    private static IEnumerable<Type> Models(Type result, ImmutableHashSet<Type> ancestors)
    {
        if (ancestors.Contains(result))
        {
            throw new InvalidOperationException($"Recursive pagination result for '{result.FullName}'.");
        }

        var path = ancestors.Add(result);
        if (!typeof(IReadModel).IsAssignableFrom(result))
        {
            return result.GetGenericArguments().SelectMany(argument => Models(argument, path));
        }

        var pages = result.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.PropertyType)
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(PaginationResult<>))
            .ToArray();

        return pages.Length == 1 ? Models(pages[0], path) : [result];
    }
}
