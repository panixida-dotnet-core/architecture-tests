using System.Reflection;
using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.Application.Querying.Sorting;
using PANiXiDA.Core.ArchitectureTests.Application.Discovery;
using PANiXiDA.Core.ArchitectureTests.Application.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Application;

/// <summary>Checks validator descriptors for queries in the test project's production assemblies.</summary>
public sealed class ApplicationSuite
{
    private readonly Type[] _queries;

    internal ApplicationSuite(Type[] queries)
    {
        _queries = queries;
    }

    /// <summary>Reads referenced projects from the test assembly's dependency manifest.</summary>
    public static ApplicationSuite Discover(Assembly testAssembly)
    {
        ArgumentNullException.ThrowIfNull(testAssembly);
        return new ApplicationSuite(QueryTypes.Discover(AppContext.BaseDirectory, testAssembly.GetName().Name!));
    }

    /// <summary>Requires the matching child validator on each pagination or sorting property.</summary>
    public void ValidateQueryValidators(Type parameterType)
    {
        ArgumentNullException.ThrowIfNull(parameterType);
        if (parameterType != typeof(PaginationParameters) && parameterType != typeof(SortingParameters))
        {
            throw new ArgumentException("Expected pagination or sorting parameters.", nameof(parameterType));
        }

        var errors = _queries.SelectMany(query => QueryValidators.Violations(query, parameterType)).ToArray();
        if (errors.Length > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
    }
}
