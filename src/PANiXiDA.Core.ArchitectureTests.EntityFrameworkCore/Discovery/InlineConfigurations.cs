using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Discovery;

internal static class InlineConfigurations
{
    private const string SourcePattern = "*.cs";
    private const string BuildOutput = "bin";
    private const string IntermediateOutput = "obj";
    private const string EntityMethod = "Entity";

    internal static HashSet<string> Find(string directory, Type[] contexts)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(directory, SourcePattern, SearchOption.AllDirectories))
        {
            if (Path.GetRelativePath(directory, path).Split(Path.DirectorySeparatorChar)
                .Any(part => part.Equals(BuildOutput, StringComparison.OrdinalIgnoreCase)
                    || part.Equals(IntermediateOutput, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot();
            var declarations = root.DescendantNodes().OfType<TypeDeclarationSyntax>()
                .Where(node => DeclaresContext(node, contexts));
            names.UnionWith(declarations.SelectMany(declaration => declaration.Members)
                .Where(member => member is not BaseTypeDeclarationSyntax)
                .SelectMany(member => member.DescendantNodes().OfType<GenericNameSyntax>())
                .Where(name => name.Identifier.ValueText == EntityMethod && name.TypeArgumentList.Arguments.Count == 1)
                .Select(name => name.TypeArgumentList.Arguments[0].ToString())
                .Select(name => name[(name.LastIndexOf('.') + 1)..]));
        }

        return names;
    }

    private static bool DeclaresContext(BaseTypeDeclarationSyntax declaration, Type[] contexts)
    {
        var space = string.Join(".", declaration.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
            .Reverse().Select(node => node.Name.ToString()));
        return contexts.Any(context => context.Namespace == space && context.Name.Split('`')[0] == declaration.Identifier.ValueText);
    }
}
