using System.Xml.Linq;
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

    internal SampleRepository(string product, bool template = false, bool singleModule = false)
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
            if (!singleModule)
            {
                AddModule(SecondModule, false);
            }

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

    internal string ProjectFile(string suffix)
    {
        return Path.Combine(ProjectDirectory(suffix), $"{_product}.{suffix}{ProjectSuffix}");
    }

    internal void RemoveReference(string source, string target)
    {
        var path = ProjectFile(source);
        var project = XDocument.Load(path);
        var relativePath = Path.GetRelativePath(ProjectDirectory(source), ProjectFile(target));
        project.Descendants("ProjectReference").Single(item => (string?)item.Attribute("Include") == relativePath).Remove();
        project.Save(path);
    }

    internal void AddDependency(string source, string target)
    {
        var name = $"{_product}.{source}";
        var directory = source == "Common" ? Path.Combine(Root, "src", name) : ProjectDirectory(source);
        var file = Path.Combine(directory, name + ProjectSuffix);
        var project = XDocument.Load(file);
        var path = Path.GetRelativePath(directory, ProjectFile(target));
        if (!project.Descendants("ProjectReference").Any(item => (string?)item.Attribute("Include") == path))
        {
            project.Root!.Add(new XElement("ItemGroup", new XElement("ProjectReference", new XAttribute("Include", path))));
            project.Save(file);
        }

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
        AddLayer(module, "Domain");
        AddLayer(module, "Application", "Domain");
        AddLayer(module, "Infrastructure", "Domain", "Application");
        AddLayer(module, "Presentation", "Application");

        if (template)
        {
            return;
        }

        AddLayer(module, "Contracts");
        var configurations = Directory.CreateDirectory(Path.Combine(Host, "Configurations", "Modules"));
        File.WriteAllText(Path.Combine(configurations.FullName, $"{module}ModuleConfiguration.cs"),
            $"namespace {_product}.Host.Configurations.Modules; public sealed class {module}ModuleConfiguration;");
    }

    private void AddLayer(string module, string layer, params string[] dependencies)
    {
        var directory = ProjectDirectory($"{module}.{layer}");
        var references = dependencies.Select(target => Path.GetRelativePath(directory, ProjectFile($"{module}.{target}")));
        CreateProject(directory, $"{_product}.{module}.{layer}", [.. references]);
    }

    private static void CreateProject(string directory, string name, params string[] references)
    {
        Directory.CreateDirectory(directory);
        var project = new XElement("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"),
            new XElement("ItemGroup", references.Select(path => new XElement("ProjectReference", new XAttribute("Include", path)))));
        project.Save(Path.Combine(directory, name + ProjectSuffix));
        File.WriteAllText(Path.Combine(directory, "Marker.cs"), $"namespace {name}; public sealed class Marker;");
    }
}
