using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal sealed class AssemblyCatalog(ProjectCatalog projects, string outputDirectory)
{
    private const string AssemblyExtension = ".dll";

    internal Dictionary<string, ProductionAssembly> Load()
    {
        return projects.ArchitecturalProjects().ToDictionary(
            project => project.Name,
            project => ReadAssembly(project.Name),
            StringComparer.Ordinal);
    }

    private ProductionAssembly ReadAssembly(string name)
    {
        var fileName = name + AssemblyExtension;
        var path = Path.Combine(outputDirectory, fileName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Required assembly '{name}' was not built at '{path}'.", path);
        }

        using var stream = File.OpenRead(path);
        using var reader = new PEReader(stream);
        var metadata = reader.GetMetadataReader();
        if (metadata.GetString(metadata.GetAssemblyDefinition().Name) != name)
        {
            throw new InvalidOperationException($"Assembly at '{path}' must be named '{name}'.");
        }

        var references = metadata.AssemblyReferences.Select(metadata.GetAssemblyReference)
            .Select(reference => metadata.GetString(reference.Name));
        var types = metadata.TypeDefinitions.Select(metadata.GetTypeDefinition)
            .Select(type => $"{metadata.GetString(type.Namespace)}.{metadata.GetString(type.Name)}")
            .ToHashSet(StringComparer.Ordinal);

        return new ProductionAssembly(outputDirectory, fileName, [.. references], types);
    }
}
