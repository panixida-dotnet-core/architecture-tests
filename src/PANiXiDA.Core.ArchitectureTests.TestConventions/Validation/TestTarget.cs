using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;
using PANiXiDA.Core.ArchitectureTests.Domain.Validation;
using PANiXiDA.Core.ArchitectureTests.TestConventions.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.Validation;

internal sealed record TestTarget(Type Type, Type[] Contracts, string RelativePath, string[]? Names)
{
    private const string Application = "Application";
    private const string Infrastructure = "Infrastructure";
    private const string Presentation = "Presentation";
    private const string UnitTests = ".UnitTests";
    private const string IntegrationTests = ".IntegrationTests";
    private const string FunctionalTests = ".FunctionalTests";

    internal static TestTarget Unit(Type type, Type[] contracts, string root, HashSet<string> sources)
    {
        var relative = TestPath.For(type, Application, UnitTests);
        var path = Path.Combine(root, relative);
        string[]? names = null;
        if (File.Exists(path))
        {
            names = sources.Contains(path) ? TestSources.MethodNames(File.ReadAllText(path)) : [];
        }

        return new TestTarget(type, contracts, relative, names);
    }

    internal static TestTarget Integration(Type type, Type[] contracts, string root)
    {
        var relative = TestPath.For(type, Infrastructure, IntegrationTests);
        var path = Path.Combine(root, relative);
        return new TestTarget(type, contracts, relative, File.Exists(path) ? IntegrationMethods.Read(File.ReadAllText(path)) : null);
    }

    internal static TestTarget Functional(Type type, string root)
    {
        var relative = TestPath.For(type, Presentation, FunctionalTests, isEndpoint: true);
        return new TestTarget(type, [], relative, File.Exists(Path.Combine(root, relative)) ? [] : null);
    }

    internal IEnumerable<string> MissingMethods()
    {
        var methods = Contracts.SelectMany(contract => contract.GetInterfaces().Append(contract))
            .SelectMany(contract => contract.GetMethods())
            .Where(method => !method.IsSpecialName)
            .Distinct();
        return Names is null ? [] : MethodCounts.Missing(Type, RelativePath, Names, methods);
    }
}
