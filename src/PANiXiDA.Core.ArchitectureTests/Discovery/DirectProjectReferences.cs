using System.Text.Json;

namespace PANiXiDA.Core.ArchitectureTests.Discovery;

internal static class DirectProjectReferences
{
    private const string BuildCommand = "msbuild";
    private const string Items = "Items";
    private const string Reference = "ProjectReference";
    private const string FullPath = "FullPath";
    private const string OutputAssembly = "ReferenceOutputAssembly";

    internal static string[] Read(string projectFile, string configuration)
    {
        const string Query = "-getItem:" + Reference;
        var output = configuration.Length == 0
            ? SdkQuery.Run(projectFile, BuildCommand, Query)
            : SdkQuery.Run(projectFile, BuildCommand, Query, $"-property:Configuration={configuration}");
        using var result = JsonDocument.Parse(output);
        return result.RootElement.GetProperty(Items).GetProperty(Reference).EnumerateArray()
            .Where(ReferencesAssembly)
            .Select(item => item.GetProperty(FullPath).GetString()!)
            .ToArray();
    }

    private static bool ReferencesAssembly(JsonElement item)
    {
        return !item.TryGetProperty(OutputAssembly, out var value)
            || !string.Equals(value.GetString(), bool.FalseString, StringComparison.OrdinalIgnoreCase);
    }
}
