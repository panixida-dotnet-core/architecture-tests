namespace PANiXiDA.Core.ArchitectureTests.TestConventions.IntegrationTests.Fixtures;

internal sealed class ModuleRepository : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();

    internal ModuleRepository()
    {
        _ = ModuleAssemblies.Application;
        var source = _root.CreateSubdirectory("src");
        foreach (var layer in new[] { "Application", "Infrastructure", "Presentation" })
        {
            File.WriteAllText(Path.Combine(source.FullName, $"{ModuleAssemblies.Module}.{layer}.csproj"), "<Project />");
        }

        Handler = Write("UnitTests/Application/HandlerTests.cs", """
            [Xunit.Fact] void Handle_Should_First() { }
            [TheoryAttribute, InlineData(1)] void Handle_Should_Second(int value) { }
            """);
        Validator = Write("UnitTests/Application/ValidatorTests.cs", "[Fact] void Check() { }");
        Integration = Write("IntegrationTests/Infrastructure/Data/CacheTests.cs", "[Fact] public void Save_Should_Work() { }");
        Endpoint = Write("FunctionalTests/Presentation/Orders/SubmitTests.cs", string.Empty);
    }

    internal string Handler { get; }
    internal string Validator { get; }
    internal string Integration { get; }
    internal string Endpoint { get; }

    internal TestConventionsSuite Discover() => TestConventionsSuite.Discover(_root.FullName);

    public void Dispose() => _root.Delete(true);

    private string Write(string relative, string body)
    {
        var path = Path.Combine(_root.FullName, "tests", "Modules", "Sales", ModuleAssemblies.Module + "." + relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"class Tests {{ {body} }}");
        return path;
    }
}
