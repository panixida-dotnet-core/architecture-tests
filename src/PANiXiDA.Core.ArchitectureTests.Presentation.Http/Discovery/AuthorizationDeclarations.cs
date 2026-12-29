using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal static class AuthorizationDeclarations
{
    private const string RequireAuthorization = "RequireAuthorization";
    private const string AllowAnonymous = "AllowAnonymous";

    internal static string[] Read(SemanticModel model, SyntaxNode scope)
    {
        return [.. scope.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>()
            .Select(call => (Call: call, Operation: model.GetOperation(call) as IInvocationOperation))
            .Where(item => item.Operation?.TargetMethod.Name is RequireAuthorization or AllowAnonymous)
            .Select(item => Format(item.Operation!.TargetMethod.Name, item.Call))
            .Distinct(StringComparer.Ordinal)];
    }

    private static string Format(string method, InvocationExpressionSyntax call)
    {
        var arguments = call.ArgumentList.Arguments.Select(argument => argument.Expression.NormalizeWhitespace().ToFullString());
        return $"{method}({string.Join(',', arguments)})";
    }
}
