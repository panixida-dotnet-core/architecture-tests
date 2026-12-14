using System.Reflection;
using System.Runtime.CompilerServices;
using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Domain.Validation;

internal sealed record DomainTest(Type Type, string RelativePath, string[]? TestNames)
{
    private const string TestSeparator = "_Should_";
    private const BindingFlags DeclaredMethods = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    internal static DomainTest Read(Type type, string root, HashSet<string> sources)
    {
        var relativePath = UnitTestPath.For(type);
        var path = Path.Combine(root, relativePath);
        if (!File.Exists(path))
        {
            return new DomainTest(type, relativePath, null);
        }

        var names = sources.Contains(path) ? TestSources.MethodNames(File.ReadAllText(path)) : [];
        return new DomainTest(type, relativePath, names);
    }

    internal IEnumerable<string> MissingMethods()
    {
        if (TestNames is null)
        {
            yield break;
        }

        var methods = Type.GetMethods(DeclaredMethods).Where(IsAccessible).GroupBy(method => method.Name, StringComparer.Ordinal);
        foreach (var group in methods)
        {
            var prefix = group.Key + TestSeparator;
            var required = group.Count();
            var found = TestNames.Count(name => name.StartsWith(prefix, StringComparison.Ordinal));
            if (found < required)
            {
                yield return $"{Type.FullName}.{group.Key}: expected {required} test method(s) starting with '{prefix}', found {found} in '{RelativePath}'.";
            }
        }
    }

    private static bool IsAccessible(MethodInfo method)
    {
        return !method.IsSpecialName
            && (method.IsPublic || method.IsAssembly || method.IsFamilyOrAssembly)
            && method.GetCustomAttribute<CompilerGeneratedAttribute>() is null;
    }
}
