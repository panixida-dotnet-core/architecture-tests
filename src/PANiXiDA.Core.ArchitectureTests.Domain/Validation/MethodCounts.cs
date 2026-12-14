using System.Reflection;

namespace PANiXiDA.Core.ArchitectureTests.Domain.Validation;

internal static class MethodCounts
{
    private const string TestSeparator = "_Should_";

    internal static IEnumerable<string> Missing(Type type, string relativePath, string[] testNames, IEnumerable<MethodInfo> methods)
    {
        foreach (var group in methods.GroupBy(method => method.Name, StringComparer.Ordinal))
        {
            var prefix = group.Key + TestSeparator;
            var required = group.Count();
            var found = testNames.Count(name => name.StartsWith(prefix, StringComparison.Ordinal));
            if (found < required)
            {
                yield return $"{type.FullName}.{group.Key}: expected {required} test method(s) starting with '{prefix}', found {found} in '{relativePath}'.";
            }
        }
    }
}
