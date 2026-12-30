using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal sealed record MappingInventory(Lazy<BoundMapping[]> Mappings, string[] PipelineViolations)
{
    private const string PresentationSuffix = "." + nameof(Layer.Presentation);
    private static readonly char[] PathSeparators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];
    private static readonly string[] ExcludedDirectories = ["bin", "obj", "Generated", "Migrations"];

    internal static async Task<MappingInventory> DiscoverAsync(string source, PresentationModule[] modules, IEnumerable<string> projects)
    {
        var root = Directory.GetParent(source)!.FullName;
        var path = SolutionProjects.Find(root) ?? throw new InvalidOperationException($"No solution found in '{root}'.");
        using var workspace = MSBuildWorkspace.Create();
        var solution = await workspace.OpenSolutionAsync(path).ConfigureAwait(false);
        var mappings = new List<MappingSource>();
        var declarations = new HashSet<string>(StringComparer.Ordinal);
        var groups = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var violations = new List<string>();
        foreach (var document in Documents(solution, projects))
        {
            var model = await document.GetSemanticModelAsync().ConfigureAwait(false);
            var relativePath = Path.GetRelativePath(root, document.FilePath!);
            violations.AddRange(HttpPipeline.Violations(model, relativePath));
            if (IsMappingDocument(document, source))
            {
                mappings.AddRange(MappingSource.Read(model, groups, relativePath, declarations));
            }
        }

        return new MappingInventory(new Lazy<BoundMapping[]>(() => Bind(mappings, modules, groups, declarations)), [.. violations]);
    }

    internal static BoundMapping[] Bind(IEnumerable<MappingSource> mappings, PresentationModule[] modules,
        Dictionary<string, string[]> groups, IEnumerable<string> declarations)
    {
        var endpoints = modules.SelectMany(module => module.Endpoints).ToDictionary(type => type.FullName!, StringComparer.Ordinal);
        var bound = mappings.OrderBy(mapping => mapping.Endpoint, StringComparer.Ordinal)
            .ThenBy(mapping => mapping.Position)
            .Select(mapping => BoundMapping.Bind(mapping, endpoints[mapping.Endpoint], groups)).ToArray();
        var missing = declarations.Intersect(endpoints.Keys, StringComparer.Ordinal)
            .Except(bound.Select(mapping => mapping.Source.Endpoint), StringComparer.Ordinal)
            .Order(StringComparer.Ordinal).ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"Missing endpoint mappings for {string.Join(", ", missing)}.");
        }

        return bound;
    }

    internal static IEnumerable<Document> Documents(Solution solution, IEnumerable<string> projects)
    {
        var paths = projects.ToHashSet<string?>(StringComparer.OrdinalIgnoreCase);
        return solution.Projects
            .Where(project => paths.Contains(project.FilePath))
            .OrderBy(project => project.FilePath, StringComparer.Ordinal)
            .SelectMany(project => project.Documents
                .Where(document => document.FilePath != null)
                .OrderBy(document => document.FilePath, StringComparer.Ordinal));
    }

    internal static bool IsMappingDocument(Document document, string source)
    {
        return Path.GetExtension(document.Project.AssemblyName) == PresentationSuffix
            && document.FilePath is { } path
            && Path.GetFullPath(path).StartsWith(source + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            && !Path.GetRelativePath(source, path).Split(PathSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Any(part => ExcludedDirectories.Contains(part, StringComparer.OrdinalIgnoreCase));
    }
}
