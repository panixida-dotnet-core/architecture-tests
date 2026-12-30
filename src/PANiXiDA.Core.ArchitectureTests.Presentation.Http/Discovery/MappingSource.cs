using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

internal sealed record MappingSource(string Endpoint, int Position, string[]? HttpVerbs, string? ExplicitName)
{
    private const string WithName = "WithName";
    private const string MethodsParameter = "httpMethods";

    internal string[] Methods => HttpVerbs
        ?? throw new InvalidOperationException($"MapMethods on {Endpoint} has no '{MethodsParameter}' argument.");

    internal string RelativePath { get; init; } = string.Empty;
    internal int LineNumber { get; init; }
    internal string[] Authorization { get; init; } = [];

    internal static MappingSource[] Read(SemanticModel? model, Dictionary<string, string[]> groups, string relativePath = "",
        HashSet<string>? declarations = null)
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
            if (Implements(symbol, HttpContracts.Group)
                && !groups.TryAdd(symbol.ToDisplayString(), AuthorizationDeclarations.Read(model, declaration)))
            {
                throw new InvalidOperationException($"Duplicate endpoint group declaration '{symbol}'.");
            }

            if (Implements(symbol, HttpContracts.Endpoint))
            {
                var endpoint = symbol.ToDisplayString();
                declarations?.Add(endpoint);
                mappings.AddRange(Invocations(model, declaration, endpoint, relativePath));
            }
        }

        return [.. mappings];
    }

    private static bool Implements(INamedTypeSymbol type, string name)
    {
        return type.AllInterfaces.Any(contract => contract.Name == name
            && contract.ContainingNamespace.ToDisplayString() == HttpContracts.Namespace);
    }

    private static IEnumerable<MappingSource> Invocations(SemanticModel model, TypeDeclarationSyntax declaration,
        string endpoint, string relativePath)
    {
        foreach (var call in declaration.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (call.Expression is MemberAccessExpressionSyntax access
                && model.GetTypeInfo(access.Expression).Type?.ToDisplayString() == HttpContracts.Builder
                && model.GetOperation(call) is IInvocationOperation operation)
            {
                var statement = call.Ancestors().OfType<ExpressionStatementSyntax>().FirstOrDefault();
                yield return new MappingSource(endpoint, call.SpanStart, HttpMethods(operation), NameOverride(model, call, statement))
                {
                    RelativePath = relativePath,
                    LineNumber = call.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                    Authorization = AuthorizationDeclarations.Read(model, statement is null ? call : statement)
                };
            }
        }
    }

    private static string[]? HttpMethods(IInvocationOperation operation)
    {
        return operation.TargetMethod.Name switch
        {
            "MapGet" => ["GET"],
            "MapPost" => ["POST"],
            "MapPut" => ["PUT"],
            "MapPatch" => ["PATCH"],
            "MapDelete" => ["DELETE"],
            "MapMethods" => operation.Arguments.SingleOrDefault(argument => argument.Parameter!.Name == MethodsParameter)
                ?.Value.DescendantsAndSelf()
                .Where(candidate => candidate.ConstantValue.HasValue)
                .Select(candidate => candidate.ConstantValue.Value)
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            _ => []
        };
    }

    private static string? NameOverride(SemanticModel model, InvocationExpressionSyntax mapping, ExpressionStatementSyntax? statement)
    {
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
