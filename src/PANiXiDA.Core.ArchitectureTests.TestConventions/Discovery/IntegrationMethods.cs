using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using PANiXiDA.Core.ArchitectureTests.Domain.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.Discovery;

internal static class IntegrationMethods
{
    internal static string[] Read(string source)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        return [.. root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(IsTest)
            .Select(method => method.Identifier.ValueText)];
    }

    private static bool IsTest(MethodDeclarationSyntax method)
    {
        return method.AttributeLists.Any(list => list.Attributes is [{ Name: IdentifierNameSyntax } attribute]
                && TestSources.IsTest(attribute))
            && string.Join(' ', method.Modifiers.Select(token => token.ValueText)) is "public" or "public async"
            && IsSupportedReturnType(method.ReturnType);
    }

    private static bool IsSupportedReturnType(TypeSyntax type)
    {
        return type is PredefinedTypeSyntax { Keyword.ValueText: "void" }
            or SimpleNameSyntax { Identifier.ValueText: "Task" or "ValueTask" };
    }
}
