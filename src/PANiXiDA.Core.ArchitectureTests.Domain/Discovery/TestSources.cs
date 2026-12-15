using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

internal static class TestSources
{
    private const string SourcePattern = "*.cs";
    private const string BuildOutput = "bin";
    private const string IntermediateOutput = "obj";

    internal static HashSet<string> Files(string root)
    {
        var tests = Path.Combine(root, TestPath.TestsDirectory);
        return Directory.EnumerateFiles(tests, SourcePattern, SearchOption.AllDirectories)
            .Where(path => !Path.GetRelativePath(tests, path).Split(Path.DirectorySeparatorChar)
                .Any(segment => segment.Equals(BuildOutput, StringComparison.OrdinalIgnoreCase)
                    || segment.Equals(IntermediateOutput, StringComparison.OrdinalIgnoreCase)))
            .ToHashSet(StringComparer.Ordinal);
    }

    internal static string[]? Read(string root, string relativePath, HashSet<string> sources)
    {
        var path = Path.Combine(root, relativePath);
        if (!File.Exists(path))
        {
            return null;
        }

        return sources.Contains(path) ? MethodNames(File.ReadAllText(path)) : [];
    }

    internal static string[] MethodNames(string source)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        return [.. root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(method => method.AttributeLists.SelectMany(list => list.Attributes).Any(IsTest))
            .Select(method => method.Identifier.ValueText)];
    }

    internal static bool IsTest(AttributeSyntax attribute)
    {
        var name = attribute.Name switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
            _ => attribute.Name.ToString()
        };
        return name is "Fact" or "FactAttribute" or "Theory" or "TheoryAttribute";
    }
}
