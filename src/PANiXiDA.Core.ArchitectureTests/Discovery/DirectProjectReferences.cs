using System.Text.Json;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal sealed record DirectProjectReferences(string Framework, string[] Paths)
{
    private const string BuildCommand = "msbuild";
    private const string Properties = "Properties";
    private const string Frameworks = "TargetFrameworks";
    private const string Items = "Items";
    private const string Reference = "ProjectReference";
    private const string FullPath = "FullPath";
    private const string OutputAssembly = "ReferenceOutputAssembly";
    private const char FrameworkSeparator = ';';

    internal static DirectProjectReferences[] Read(string projectFile, string configuration)
    {
        List<string> arguments = ["-getItem:" + Reference, "-getProperty:" + Frameworks];
        if (configuration.Length > 0)
        {
            arguments.Add($"-property:Configuration={configuration}");
        }

        using var result = JsonDocument.Parse(SdkQuery.Run(projectFile, BuildCommand, [.. arguments]));
        var frameworks = result.RootElement.GetProperty(Properties).GetProperty(Frameworks).GetString()!
            .Split(FrameworkSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (frameworks.Length == 0)
        {
            return [new DirectProjectReferences(string.Empty, ReadPaths(result))];
        }

        return [.. frameworks.Select(ReadFramework)];

        DirectProjectReferences ReadFramework(string framework)
        {
            var output = SdkQuery.Run(projectFile, BuildCommand, [.. arguments, $"-property:TargetFramework={framework}"]);
            using var inner = JsonDocument.Parse(output);
            return new DirectProjectReferences(framework, ReadPaths(inner));
        }
    }

    private static string[] ReadPaths(JsonDocument result)
    {
        return [.. result.RootElement.GetProperty(Items).GetProperty(Reference).EnumerateArray()
            .Where(ReferencesAssembly)
            .Select(item => item.GetProperty(FullPath).GetString()!)];
    }

    private static bool ReferencesAssembly(JsonElement item)
    {
        return !item.TryGetProperty(OutputAssembly, out var value)
            || !string.Equals(value.GetString(), bool.FalseString, StringComparison.OrdinalIgnoreCase);
    }
}
