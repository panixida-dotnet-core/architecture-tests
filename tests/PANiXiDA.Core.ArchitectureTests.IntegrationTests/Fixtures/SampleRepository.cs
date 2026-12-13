using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;

internal sealed class SampleRepository : IDisposable
{
    private const string Framework = "net10.0";
    private const string FirstModule = "Orders";
    private const string SecondModule = "Shipping";
    private const string ProjectSuffix = ".csproj";
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();
    private readonly string _product;
    private readonly string _modules;

    internal SampleRepository(string product, bool template = false)
    {
        _product = product;
        _modules = template ? "Module" : "Modules";
        Tests = _root.CreateSubdirectory("tests/Checks").FullName;
        Host = _root.CreateSubdirectory($"src/{product}.Host").FullName;
        File.WriteAllText(Path.Combine(Root, "Directory.Build.props"), $"""
            <Project>
              <PropertyGroup>
                <TargetFramework>{Framework}</TargetFramework>
              </PropertyGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(Root, "global.json"), """
            { "test": { "runner": "Microsoft.Testing.Platform" } }
            """);
        AddModule(FirstModule, template);
        if (!template)
        {
            AddModule(SecondModule, false);
            CreateProject(_root.CreateSubdirectory($"src/{product}.Common").FullName, $"{product}.Common");
        }

        CreateProject(Host, $"{product}.Host", $"../{_modules}/**/*.csproj;../*.Common/*.csproj");
    }

    internal string Root => _root.FullName;

    internal string Tests { get; }

    internal string Host { get; }

    internal string Output => Path.Combine(Host, "bin", "Debug", Framework);

    internal string ProjectDirectory(string suffix)
    {
        return Path.Combine(Root, "src", _modules, $"{_product}.{suffix}");
    }

    internal void AddDependency(string source, string target)
    {
        var name = $"{_product}.{source}";
        var directory = source == "Common" ? Path.Combine(Root, "src", name) : ProjectDirectory(source);
        var referencedProject = Path.Combine(ProjectDirectory(target), $"{_product}.{target}{ProjectSuffix}");
        CreateProject(directory, name, Path.GetRelativePath(directory, referencedProject));
        File.WriteAllText(Path.Combine(directory, "Dependency.cs"), $$"""
            namespace {{name}};
            public sealed class Dependency { public {{_product}}.{{target}}.Marker Value { get; set; } }
            """);
    }

    internal Task<string> BuildAsync()
    {
        return DotNet.RunAsync(Host, "build", "--verbosity", "quiet");
    }

    internal ArchitectureSuite Discover()
    {
        return ArchitectureSuite.Discover(Tests, Output);
    }

    public void Dispose()
    {
        _root.Delete(true);
    }

    private void AddModule(string module, bool template)
    {
        string[] layers = ["Domain", "Application", "Infrastructure", "Presentation"];
        foreach (var layer in layers)
        {
            CreateProject(ProjectDirectory($"{module}.{layer}"), $"{_product}.{module}.{layer}");
        }

        if (template)
        {
            return;
        }

        CreateProject(ProjectDirectory($"{module}.Contracts"), $"{_product}.{module}.Contracts");
        var configurations = Directory.CreateDirectory(Path.Combine(Host, "Configurations", "Modules"));
        File.WriteAllText(Path.Combine(configurations.FullName, $"{module}ModuleConfiguration.cs"),
            $"namespace {_product}.Host.Configurations.Modules; public sealed class {module}ModuleConfiguration;");
    }

    private static void CreateProject(string directory, string name, string? reference = null)
    {
        Directory.CreateDirectory(directory);
        var item = reference == null ? "" : $"<ItemGroup><ProjectReference Include=\"{reference}\" /></ItemGroup>";
        File.WriteAllText(Path.Combine(directory, name + ProjectSuffix), $"<Project Sdk=\"Microsoft.NET.Sdk\">{item}</Project>");
        File.WriteAllText(Path.Combine(directory, "Marker.cs"), $"namespace {name}; public sealed class Marker;");
    }
}
