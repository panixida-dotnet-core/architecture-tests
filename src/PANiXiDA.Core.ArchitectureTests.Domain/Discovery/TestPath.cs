namespace PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

internal static class TestPath
{
    internal const string TestsDirectory = "tests";
    private const string ModulesDirectory = "Modules";
    private const string DomainDirectory = "Domain";
    private const string UnitTestsSuffix = ".UnitTests";
    private const string FileSuffix = "Tests.cs";
    private const char GenericArity = '`';

    internal static string For(Type type) => For(type, DomainDirectory, UnitTestsSuffix);

    internal static string For(Type type, string layer, string suffix, bool isEndpoint = false)
    {
        var assembly = type.Assembly.GetName().Name!;
        var module = assembly[..assembly.LastIndexOf('.')];
        var shortName = module[(module.LastIndexOf('.') + 1)..];
        var relativeNamespace = RelativeNamespace(type, assembly);
        if (isEndpoint && relativeNamespace.Length == 0)
        {
            throw new InvalidOperationException($"Namespace of '{type.FullName}' must start with '{assembly}.'");
        }

        var name = isEndpoint ? type.Name : type.Name.Split(GenericArity)[0];
        return Path.Combine(TestsDirectory, ModulesDirectory, shortName, module + suffix, layer,
            relativeNamespace.Replace('.', Path.DirectorySeparatorChar), name + FileSuffix);
    }

    internal static string RelativeNamespace(Type type, string assembly)
    {
        var name = type.Namespace ?? throw new InvalidOperationException($"Production type '{type.FullName}' does not have a namespace.");
        if (name == assembly)
        {
            return string.Empty;
        }

        var prefix = assembly + ".";
        return name.StartsWith(prefix, StringComparison.Ordinal)
            ? name[prefix.Length..]
            : throw new InvalidOperationException($"Production type namespace '{name}' must be '{assembly}' or start with '{prefix}'.");
    }
}
