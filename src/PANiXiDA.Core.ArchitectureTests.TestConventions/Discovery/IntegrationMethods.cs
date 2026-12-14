using System.Text.RegularExpressions;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.Discovery;

internal static partial class IntegrationMethods
{
    private const string NameGroup = "name";

    internal static string[] Read(string source)
    {
        return [.. TestMethodPattern().Matches(source).Select(match => match.Groups[NameGroup].Value)];
    }

    [GeneratedRegex(
        @"\[(?:Fact|Theory)(?:Attribute)?(?:\([^\]]*\))?\]" +
        @"(?:\s*\[[^\]]+\])*\s*" +
        @"public\s+(?:async\s+)?" +
        @"(?:void|(?:Task|ValueTask)(?:<[^>]+>)?)\s+" +
        @"(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*\(",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking)]
    private static partial Regex TestMethodPattern();
}
