using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests.Discovery;

public sealed class MappingSourceTests
{
    private const string Contracts = """
        using PANiXiDA.Core.Presentation.Http.Endpoints;
        namespace PANiXiDA.Core.Presentation.Http.Endpoints
        {
            public interface IEndpoint { }
            public interface IEndpointGroup { }
            public interface IInherited : IEndpoint { }
            public class EndpointMapBuilder
            {
                public Handler MapGet() => new();
                public void MapPost() { }
                public void MapPut() { }
                public void MapPatch() { }
                public void MapDelete() { }
                public void MapMethods(string route, string[] httpMethods) { }
                public Handler MapMethods() => new();
                public void Other() { }
            }
            public class Handler
            {
                public Handler WithName(string name) => this;
                public Handler Metadata() => this;
                public Handler RequireAuthorization(params string[] names) => this;
                public Handler AllowAnonymous() => this;
            }
        }
        """;

    [Fact(DisplayName = "The semantic receiver and inherited contract identify builder calls in the whole type")]
    public void Read_WithDifferentMethods_UsesOnlyBoundBuilderCalls()
    {
        var model = Compile("""
            class Local { public void MapGet() { } }
            class Other { void Map(EndpointMapBuilder b) => b.MapPost(); }
            namespace Foreign
            {
                interface IEndpoint { }
                class Lookalike : IEndpoint { void Map(EndpointMapBuilder b) => b.MapPost(); }
            }
            class Orders : IInherited
            {
                void Map(EndpointMapBuilder b, string dynamicMethod)
                {
                    const string head = "HEAD";
                    new Local().MapGet();
                    Missing();
                    System.MapGet();
                    Unknown.MapGet();
                    b.Missing();
                    b.MapGet();
                    b.MapPost();
                    b.MapPut();
                    b.MapPatch();
                    b.MapDelete();
                    b.MapMethods("unrelated", httpMethods: new[] { head, "head", "OPTIONS", dynamicMethod });
                    b.Other();
                }
            }
            """);

        var mappings = MappingSource.Read(model, []);

        mappings.ShouldAllBe(item => item.Endpoint == "Orders");
        mappings.Select(item => string.Join(',', item.Methods)).ShouldBe(["GET", "POST", "PUT", "PATCH", "DELETE", "HEAD,OPTIONS", ""]);
        MappingSource.Read(null, []).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Endpoint declarations are collected even when a mapping is missing")]
    public void Read_WithUnmappedEndpoint_RecordsItsDeclaration()
    {
        var model = Compile("""
            class Orders : IEndpoint { }
            class Unrelated { }
            """);
        var declarations = new HashSet<string>(StringComparer.Ordinal);

        var mappings = MappingSource.Read(model, [], declarations: declarations);

        mappings.ShouldBeEmpty();
        declarations.ShouldContain("Orders");
        declarations.ShouldNotContain("Unrelated");
    }

    [Fact(DisplayName = "Authorization discovery remains independent of the MapMethods parameter signature")]
    public void Read_WithCustomMapMethods_LeavesMethodValidationToRouteDiscovery()
    {
        var model = Compile("""
            class Orders : IEndpoint
            {
                void Map(EndpointMapBuilder builder)
                {
                    builder.MapMethods().RequireAuthorization("orders");
                }
            }
            """);

        var mapping = MappingSource.Read(model, []).Single();

        mapping.Authorization.ShouldBe(["RequireAuthorization(\"orders\")"]);
        Should.Throw<InvalidOperationException>(() => _ = mapping.Methods).Message.ShouldContain("httpMethods");
    }

    [Fact(DisplayName = "Only enclosing constant WithName calls in expression statements override the endpoint name")]
    public void Read_WithChainedNames_PreservesSourceTraversalAndFallback()
    {
        var model = Compile("""
            class Orders : IEndpoint
            {
                void Map(EndpointMapBuilder b, string name)
                {
                    const string prefix = "Get";
                    b.MapGet().Metadata().WithName(prefix + nameof(Orders));
                    b.MapGet().WithName("inner").WithName("outer");
                    b.MapGet().WithName(name);
                    var assigned = b.MapGet().WithName("assigned");
                    Pair(b.MapGet(), b.MapGet().WithName("sibling"));
                    b.MapGet().Unknown();
                }
                void Arrow(EndpointMapBuilder b) => b.MapGet().WithName("expression");
                void Pair(Handler first, Handler second) { }
            }
            """);

        var names = MappingSource.Read(model, []).Select(mapping => mapping.ExplicitName);

        names.ShouldBe(["GetOrders", "inner", null, null, null, "sibling", null, null]);
    }

    [Fact(DisplayName = "Source keys preserve the declaring type even for abstract and nested endpoints")]
    public void Read_WithNonBindableDeclarations_PreservesSourceIdentities()
    {
        var model = Compile("""
            abstract class Parent : IEndpoint { public void Map(EndpointMapBuilder b) => b.MapGet(); }
            class Derived : Parent { }
            class Container { public class Child : IEndpoint { void Map(EndpointMapBuilder b) => b.MapPost(); } }
            """);

        var sources = MappingSource.Read(model, []);

        sources.Select(mapping => mapping.Endpoint).ShouldBe(["Parent", "Container.Child"]);
        foreach (var source in sources)
        {
            Should.Throw<KeyNotFoundException>(() => MappingInventory.Bind([source], [], [], [])).Message.ShouldContain(source.Endpoint);
        }
    }

    [Fact(DisplayName = "The group uses the entire declaration and the endpoint uses only its enclosing expression statement")]
    public void Read_WithDynamicDeclarations_NormalizesExpressionsWithoutEvaluation()
    {
        var model = Compile("""
            class Group : IEndpointGroup
            {
                string GetPolicy() => throw new System.Exception();
                void Register(Handler group) => group.RequireAuthorization(GetPolicy( ), "A").AllowAnonymous();
            }
            class Read : IEndpoint
            {
                string GetPolicy() => throw new System.Exception();
                void Map(EndpointMapBuilder builder)
                {
                    builder.MapGet().RequireAuthorization(GetPolicy(), "A").AllowAnonymous().AllowAnonymous();
                    var value = builder.MapGet().RequireAuthorization(GetPolicy(), "A");
                    builder.MapGet().Unknown();
                }
                void Arrow(EndpointMapBuilder builder) => builder.MapGet().AllowAnonymous();
            }
            """);
        var groups = new Dictionary<string, string[]>(StringComparer.Ordinal);

        var mappings = MappingSource.Read(model, groups, "src/Read.cs");

        groups["Group"].ShouldBe(["AllowAnonymous()", "RequireAuthorization(GetPolicy(),\"A\")"]);
        mappings[0].Authorization.ShouldBe(groups["Group"]);
        mappings[0].RelativePath.ShouldBe("src/Read.cs");
        mappings[0].LineNumber.ShouldBe(model.SyntaxTree.GetText(TestContext.Current.CancellationToken).Lines.GetLineFromPosition(mappings[0].Position).LineNumber + 1);
        mappings.Length.ShouldBe(4);
        mappings.Skip(1).ShouldAllBe(mapping => mapping.Authorization.Length == 0);
    }

    [Fact(DisplayName = "Repeated endpoint group declarations fail discovery")]
    public void Read_WithDuplicateGroups_Throws()
    {
        var model = Compile("partial class Group : IEndpointGroup { } partial class Group { }");

        Should.Throw<InvalidOperationException>(() => MappingSource.Read(model, [])).Message.ShouldContain("Group");
    }

    private static SemanticModel Compile(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(Contracts + Environment.NewLine + source);
        var compilation = CSharpCompilation.Create("Orders.Presentation", [tree],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
        return compilation.GetSemanticModel(tree);
    }
}
