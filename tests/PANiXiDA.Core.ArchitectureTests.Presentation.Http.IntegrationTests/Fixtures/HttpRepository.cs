using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.IntegrationTests.Fixtures;

internal sealed class HttpRepository : IDisposable
{
    private static readonly PortableExecutableReference Domain = Compile("PANiXiDA.Core.Domain",
        "namespace PANiXiDA.Core.Domain.AggregateRoots; public interface IAggregateRoot { }");
    internal const string Contracts = """
        namespace PANiXiDA.Core.Presentation.Http.Endpoints
        {
            public interface IEndpointGroup
            {
                string Route => "/Orders//";
                string ApiVersion => "1.0";
            }
            public interface IEndpoint
            {
                string Name => "List";
                string Route => "//Items/";
            }
            public interface IEndpoint<TGroup> : IEndpoint { }
            public class EndpointMapBuilder
            {
                public void MapGet() { }
            }
        }
        """;
    private static readonly PortableExecutableReference Http = Compile("PANiXiDA.Core.Presentation.Http", Contracts);
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();

    internal string Root => _root.FullName;

    internal string AddModule(string groups, bool aggregate = true, bool contracts = true)
    {
        var module = $"Store{Guid.NewGuid():N}.Sales";
        var source = _root.CreateSubdirectory("src");
        string[] layers = ["Domain", "Application", "Infrastructure", "Presentation"];
        foreach (var layer in contracts ? layers.Append("Contracts") : layers)
        {
            File.WriteAllText(Path.Combine(source.FullName, $"{module}.{layer}.csproj"), "<Project />");
        }

        Compile(module + ".Domain", aggregate ? $$"""
            namespace {{module}}.Domain;
            public abstract class Root : PANiXiDA.Core.Domain.AggregateRoots.IAggregateRoot { }
            public sealed class Order : Root { }
            """ : string.Empty, Domain);
        Compile(module + ".Presentation", """
            using PANiXiDA.Core.Presentation.Http.Endpoints;
            public class Global : IEndpointGroup { }
            namespace Unrelated { public class Other : IEndpointGroup { } }
            """ + Environment.NewLine + groups.Replace("MODULE", module, StringComparison.Ordinal), Http);
        return module;
    }

    public void Dispose() => _root.Delete(true);

    private static PortableExecutableReference Compile(string name, string source, params MetadataReference[] references)
    {
        var compilation = CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(source)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location), .. references],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));
        stream.Position = 0;
        AssemblyLoadContext.Default.LoadFromStream(stream);
        return MetadataReference.CreateFromImage(stream.ToArray());
    }
}
