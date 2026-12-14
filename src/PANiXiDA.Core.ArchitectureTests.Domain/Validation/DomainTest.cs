using System.Reflection;
using System.Runtime.CompilerServices;
using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Domain.Validation;

internal sealed record DomainTest(Type Type, string RelativePath, string[]? TestNames)
{
    internal static DomainTest Read(Type type, string root, HashSet<string> sources)
    {
        var relativePath = TestPath.For(type);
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
        return TestNames is null ? [] : MethodCounts.Missing(Type, RelativePath, TestNames, Type.GetTypeInfo().DeclaredMethods.Where(IsAccessible));
    }

    private static bool IsAccessible(MethodInfo method)
    {
        return !method.IsSpecialName
            && (method.IsPublic || method.IsAssembly || method.IsFamilyOrAssembly)
            && method.GetCustomAttribute<CompilerGeneratedAttribute>() is null;
    }
}
