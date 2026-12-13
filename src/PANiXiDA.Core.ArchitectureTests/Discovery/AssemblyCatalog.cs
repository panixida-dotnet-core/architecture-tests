using System.Reflection;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal sealed class AssemblyCatalog(ProjectCatalog projects, string outputDirectory)
{
    private const string AssemblyExtension = ".dll";

    internal Dictionary<string, Assembly> Load()
    {
        return projects.ArchitecturalProjects().ToDictionary(
            project => project.Name,
            project => LoadAssembly(project.Name),
            StringComparer.Ordinal);
    }

    private Assembly LoadAssembly(string name)
    {
        var path = Path.Combine(outputDirectory, name + AssemblyExtension);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Required assembly '{name}' was not built at '{path}'.", path);
        }

        var assembly = Assembly.LoadFrom(path);
        if (assembly.GetName().Name != name)
        {
            throw new InvalidOperationException($"Assembly at '{path}' must be named '{name}'.");
        }

        return assembly;
    }
}
