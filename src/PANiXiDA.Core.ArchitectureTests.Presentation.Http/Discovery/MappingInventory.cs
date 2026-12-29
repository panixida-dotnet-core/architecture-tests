using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal static class MappingInventory
{
    private const string SolutionPattern = "*.slnx";
    private const string PresentationSuffix = "." + nameof(Layer.Presentation);
    private static readonly char[] PathSeparators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];
    private static readonly string[] ExcludedDirectories = ["bin", "obj", "Generated", "Migrations"];

    internal static async Task<BoundMapping[]> DiscoverAsync(string source, PresentationModule[] modules)
    {
        var root = Directory.GetParent(source)!.FullName;
        var path = Directory.EnumerateFiles(root, SolutionPattern).Single();
        using var workspace = MSBuildWorkspace.Create();
        var solution = await workspace.OpenSolutionAsync(path).ConfigureAwait(false);
        var mappings = new List<MappingSource>();
        var groups = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var document in Documents(solution, source))
        {
            var model = await document.GetSemanticModelAsync().ConfigureAwait(false);
            mappings.AddRange(MappingSource.Read(model, groups, Path.GetRelativePath(root, document.FilePath!)));
        }

        return Bind(mappings, modules, groups);
    }

    internal static BoundMapping[] Bind(IEnumerable<MappingSource> mappings, PresentationModule[] modules, Dictionary<string, string[]> groups)
    {
        var endpoints = modules.SelectMany(module => module.Endpoints).ToDictionary(type => type.FullName!, StringComparer.Ordinal);
        return [.. mappings.OrderBy(mapping => mapping.Endpoint, StringComparer.Ordinal)
            .ThenBy(mapping => mapping.Position)
            .Select(mapping => BoundMapping.Bind(mapping, endpoints[mapping.Endpoint], groups))];
    }

    internal static IEnumerable<Document> Documents(Solution solution, string source)
    {
        var prefix = source + Path.DirectorySeparatorChar;
        return solution.Projects
            .Where(project => IsSource(project.FilePath, prefix)
                && Path.GetExtension(project.AssemblyName) == PresentationSuffix)
            .OrderBy(project => project.FilePath, StringComparer.Ordinal)
            .SelectMany(project => project.Documents
                .Where(document => IsSource(document.FilePath, prefix)
                    && !document.FilePath!.Split(PathSeparators, StringSplitOptions.RemoveEmptyEntries)
                        .Any(part => ExcludedDirectories.Contains(part, StringComparer.OrdinalIgnoreCase)))
                .OrderBy(document => document.FilePath, StringComparer.Ordinal));
    }

    private static bool IsSource(string? path, string prefix)
    {
        return path is not null && Path.GetFullPath(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
