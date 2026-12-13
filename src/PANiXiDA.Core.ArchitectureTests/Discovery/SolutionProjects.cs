namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal static class SolutionProjects
{
    private const string XmlSolution = "*.slnx";
    private const string ClassicSolution = "*.sln";
    private const string ProjectExtension = ".csproj";
    private const string SolutionCommand = "sln";
    private const string ListCommand = "list";

    internal static string? Find(string root)
    {
        var solutions = Directory.GetFiles(root, XmlSolution);
        if (solutions.Length == 0)
        {
            solutions = Directory.GetFiles(root, ClassicSolution);
        }

        if (solutions.Length > 1)
        {
            throw new InvalidOperationException($"Multiple solutions found in '{root}'. Cannot determine the production solution.");
        }

        return solutions.SingleOrDefault();
    }

    internal static string[] Read(string solution)
    {
        var directory = Path.GetDirectoryName(solution)!;
        return SdkQuery.Run(solution, SolutionCommand, ListCommand)
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.EndsWith(ProjectExtension, StringComparison.OrdinalIgnoreCase))
            .Select(line => Path.GetFullPath(line.Replace('\\', '/'), directory))
            .ToArray();
    }
}
