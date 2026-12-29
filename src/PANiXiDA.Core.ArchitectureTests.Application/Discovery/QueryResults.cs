using System.Reflection;
using PANiXiDA.Core.Application.Querying;
using PANiXiDA.Core.Application.Querying.Pagination;

namespace PANiXiDA.Core.ArchitectureTests.Application.Discovery;

internal static class QueryResults
{
    internal static Type[] ReadModels(Type query)
    {
        return [.. QueryTypes.Contracts(query)
            .SelectMany(contract => Models(contract.GetGenericArguments()[0]))
            .Distinct()];
    }

    private static IEnumerable<Type> Models(Type result)
    {
        if (!typeof(IReadModel).IsAssignableFrom(result))
        {
            return result.GetGenericArguments().SelectMany(Models);
        }

        var pages = result.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.PropertyType)
            .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(PaginationResult<>))
            .ToArray();

        return pages.Length == 1 ? Models(pages[0]) : [result];
    }
}
