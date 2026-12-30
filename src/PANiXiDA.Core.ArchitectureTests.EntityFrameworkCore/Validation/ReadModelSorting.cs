using System.Reflection;
using PANiXiDA.Core.Application.Querying.Sorting;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Sorting;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Validation;

internal static class ReadModelSorting
{
    private const string DefaultProperty = nameof(IReadModelSorting<>.DefaultSorting);

    internal static IEnumerable<string> Violations(IEnumerable<Type> types)
    {
        return types.Where(type => type is { IsClass: true, IsAbstract: false }
                && type.GetInterfaces().Any(contract => contract.IsGenericType
                    && contract.GetGenericTypeDefinition() == typeof(IReadModelSorting<>)))
            .Where(type => type.GetProperty(DefaultProperty, BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null) is not SortingParameters { HasSorting: true })
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .Select(type => $"{type.FullName}: DefaultSorting must contain at least one sorting field.");
    }
}
