using System.Xml.Linq;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal sealed record ProductionProject(string FilePath, string SourceRoot, Layer Layer, string[] References)
{
    private const string TestProperty = "IsTestProject";
    private const string ReferenceElement = "ProjectReference";
    private const string IncludeAttribute = "Include";
    private const char IncludeSeparator = ';';

    private static readonly string[] TestSuffixes =
        [".Tests", ".UnitTests", ".IntegrationTests", ".FunctionalTests", ".ArchitectureTests"];

    private static readonly Dictionary<string, Layer> Layers =
        Enum.GetValues<Layer>().ToDictionary(layer => layer.ToString(), StringComparer.Ordinal);

    internal string Name { get; } = Path.GetFileNameWithoutExtension(FilePath);

    internal string Prefix => Name[..Name.LastIndexOf('.')];

    internal bool IsListedIn(IEnumerable<string> paths)
    {
        return paths.Any(path => Path.GetRelativePath(FilePath, path) == ".");
    }

    internal static ProductionProject? Read(string projectFile, string sourceRoot)
    {
        var name = Path.GetFileNameWithoutExtension(projectFile);
        var project = XDocument.Load(projectFile);
        if (TestSuffixes.Any(suffix => name.EndsWith(suffix, StringComparison.Ordinal))
            || project.Descendants().Any(IsTestMarker))
        {
            return null;
        }

        var directory = Path.GetDirectoryName(projectFile)!;
        var references = project.Descendants()
            .Where(element => element.Name.LocalName == ReferenceElement)
            .Select(element => (string?)element.Attribute(IncludeAttribute))
            .OfType<string>()
            .SelectMany(include => include.Split(IncludeSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(include => Path.GetFullPath(include.Replace('\\', '/'), directory))
            .Select(Path.GetFileNameWithoutExtension)
            .Where(target => !string.IsNullOrWhiteSpace(target))
            .Cast<string>()
            .ToArray();

        return new ProductionProject(projectFile, sourceRoot, IdentifyLayer(name), references);
    }

    internal static Layer IdentifyLayer(string name)
    {
        int separator = name.LastIndexOf('.');
        return separator > 0 ? Layers.GetValueOrDefault(name[(separator + 1)..]) : Layer.Other;
    }

    private static bool IsTestMarker(XElement element)
    {
        return element.Name.LocalName == TestProperty && string.Equals(element.Value.Trim(), bool.TrueString, StringComparison.OrdinalIgnoreCase);
    }
}
