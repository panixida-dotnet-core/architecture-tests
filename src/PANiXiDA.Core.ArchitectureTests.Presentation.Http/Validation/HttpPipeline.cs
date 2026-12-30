using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

internal static class HttpPipeline
{
    private const string Extensions = HttpContracts.AssemblyName + ".DependencyInjection.ServiceCollectionExtensions";

    internal static IEnumerable<string> Violations(SemanticModel? model, string path)
    {
        if (model is null)
        {
            throw new InvalidOperationException($"Cannot bind source document '{path}'.");
        }

        foreach (var call in model.SyntaxTree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (call.Expression.GetLastToken().ValueText is "AddHttp" or "UseHttp"
                && model.GetSymbolInfo(call).Symbol is IMethodSymbol method
                && method.ContainingAssembly.Name == HttpContracts.AssemblyName
                && method.ContainingType.ToDisplayString() == Extensions)
            {
                yield return $"{path}:{call.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {method.Name} must be called from Host.";
            }
        }
    }
}
