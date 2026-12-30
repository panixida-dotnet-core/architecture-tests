using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using Mono.Cecil;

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

    internal static bool DeclaresIdentity(string directory, IdentityMapping mapping)
    {
        if (!Find(directory, [mapping.Context]).Contains(mapping.Entity.Name))
        {
            return false;
        }

        using var module = ModuleDefinition.ReadModule(mapping.Context.Assembly.Location);
        var context = (TypeDefinition)module.LookupToken(mapping.Context.MetadataToken);
        var entity = (TypeDefinition)module.LookupToken(mapping.Entity.MetadataToken);
        return context.Methods.Where(method => method.HasBody)
            .SelectMany(method => method.Body.Instructions)
            .Select(instruction => instruction.Operand)
            .OfType<GenericInstanceMethod>()
            .Any(method => method.Name == EntityMethod && method.DeclaringType.FullName == typeof(ModelBuilder).FullName
                && method.GenericArguments.SequenceEqual([entity]));
    }

    private static bool DeclaresContext(BaseTypeDeclarationSyntax declaration, Type[] contexts)
    {
        var space = string.Join(".", declaration.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
            .Reverse().Select(node => node.Name.ToString()));
        return contexts.Any(context => context.Namespace == space && context.Name.Split('`')[0] == declaration.Identifier.ValueText);
    }
}
