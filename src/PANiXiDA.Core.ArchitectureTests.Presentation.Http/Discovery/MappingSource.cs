using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal sealed record MappingSource(string Endpoint, int Position, string[] Methods, string? ExplicitName)
{
    private const string WithName = "WithName";
    private const string MethodsParameter = "httpMethods";

    internal static MappingSource[] Read(SemanticModel? model, HashSet<string> groups)
    {
        if (model is null)
        {
            return [];
        }

        var mappings = new List<MappingSource>();
        var root = model.SyntaxTree.GetRoot();
        foreach (var declaration in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
        {
            var symbol = model.GetDeclaredSymbol(declaration)!;
            if (Implements(symbol, HttpContracts.Group) && !groups.Add(symbol.ToDisplayString()))
            {
                throw new InvalidOperationException($"Duplicate endpoint group declaration '{symbol}'.");
            }

            if (Implements(symbol, HttpContracts.Endpoint))
            {
                mappings.AddRange(Invocations(model, declaration, symbol.ToDisplayString()));
            }
        }

        return [.. mappings];
    }

    private static bool Implements(INamedTypeSymbol type, string name)
    {
        return type.AllInterfaces.Any(contract => contract.Name == name
            && contract.ContainingNamespace.ToDisplayString() == HttpContracts.Namespace);
    }

    private static IEnumerable<MappingSource> Invocations(SemanticModel model, TypeDeclarationSyntax declaration, string endpoint)
    {
        foreach (var call in declaration.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (call.Expression is MemberAccessExpressionSyntax access
                && model.GetTypeInfo(access.Expression).Type?.ToDisplayString() == HttpContracts.Builder
                && model.GetOperation(call) is IInvocationOperation operation)
            {
                yield return new MappingSource(endpoint, call.SpanStart, HttpMethods(operation), NameOverride(model, call));
            }
        }
    }

    private static string[] HttpMethods(IInvocationOperation operation)
    {
        return operation.TargetMethod.Name switch
        {
            "MapGet" => ["GET"],
            "MapPost" => ["POST"],
            "MapPut" => ["PUT"],
            "MapPatch" => ["PATCH"],
            "MapDelete" => ["DELETE"],
            "MapMethods" => [.. operation.Arguments.Single(argument => argument.Parameter!.Name == MethodsParameter)
                .Value.DescendantsAndSelf()
                .Where(candidate => candidate.ConstantValue.HasValue)
                .Select(candidate => candidate.ConstantValue.Value)
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)],
            _ => []
        };
    }

    private static string? NameOverride(SemanticModel model, InvocationExpressionSyntax mapping)
    {
        var statement = mapping.Ancestors().OfType<ExpressionStatementSyntax>().FirstOrDefault();
        if (statement is null)
        {
            return null;
        }

        return statement.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Where(call => call != mapping && call.Span.Contains(mapping.Span)
                && model.GetOperation(call) is IInvocationOperation operation && operation.TargetMethod.Name == WithName)
            .SelectMany(call => call.ArgumentList.Arguments.Take(1))
            .Select(argument => model.GetConstantValue(argument.Expression))
            .Where(value => value.HasValue)
            .Select(value => value.Value)
            .OfType<string>()
            .LastOrDefault();
    }
}
