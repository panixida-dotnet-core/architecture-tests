namespace PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

internal static class UnitTestPath
{
    internal const string TestsDirectory = "tests";
    private const string ModulesDirectory = "Modules";
    private const string DomainDirectory = "Domain";
    private const string UnitTestsSuffix = ".UnitTests";
    private const string FileSuffix = "Tests.cs";
    private const char GenericArity = '`';

    internal static string For(Type type)
    {
        var assembly = type.Assembly.GetName().Name!;
        var module = assembly[..assembly.LastIndexOf('.')];
        var shortName = module[(module.LastIndexOf('.') + 1)..];
        var relativeNamespace = RelativeNamespace(type, assembly);
        return Path.Combine(TestsDirectory, ModulesDirectory, shortName, module + UnitTestsSuffix, DomainDirectory,
            relativeNamespace.Replace('.', Path.DirectorySeparatorChar), type.Name.Split(GenericArity)[0] + FileSuffix);
    }

    internal static string RelativeNamespace(Type type, string assembly)
    {
        var name = type.Namespace ?? throw new InvalidOperationException($"Domain type '{type.FullName}' does not have a namespace.");
        if (name == assembly)
        {
            return string.Empty;
        }

        var prefix = assembly + ".";
        return name.StartsWith(prefix, StringComparison.Ordinal)
            ? name[prefix.Length..]
            : throw new InvalidOperationException($"Domain type namespace '{name}' must be '{assembly}' or start with '{prefix}'.");
    }
}
