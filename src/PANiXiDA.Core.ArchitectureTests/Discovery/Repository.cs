using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal static class Repository
{
    private const string ProjectPattern = "*.csproj";
    private const string BuildOutput = "bin";
    private const string IntermediateOutput = "obj";

    internal static string FindSource(string startDirectory, string root)
    {
        if (root.Length > 0)
        {
            var source = Path.Combine(Path.GetFullPath(root, startDirectory), ArchitectureProfile.SourceDirectory);
            return Directory.Exists(source) ? source : throw new DirectoryNotFoundException(source);
        }

        for (var directory = new DirectoryInfo(startDirectory); directory != null; directory = directory.Parent)
        {
            var source = Path.Combine(directory.FullName, ArchitectureProfile.SourceDirectory);
            if (Directory.Exists(source))
            {
                return source;
            }
        }

        throw new DirectoryNotFoundException($"No '{ArchitectureProfile.SourceDirectory}' directory above '{startDirectory}'.");
    }

    internal static ProductionProject[] Discover(string source)
    {
        return [.. Directory.EnumerateFiles(source, ProjectPattern, SearchOption.AllDirectories)
            .Where(path => !Path.GetRelativePath(source, path).Split(Path.DirectorySeparatorChar)
                .Any(segment => segment is BuildOutput or IntermediateOutput))
            .Order(StringComparer.Ordinal)
            .Select(path => ProductionProject.Read(path, source))
            .OfType<ProductionProject>()];
    }
}
