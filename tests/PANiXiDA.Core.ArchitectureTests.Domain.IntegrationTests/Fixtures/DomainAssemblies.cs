using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace PANiXiDA.Core.ArchitectureTests.Domain.IntegrationTests.Fixtures;

internal static class DomainAssemblies
{
    internal const string Module = "Store.Sales";
    private const string CoreName = "PANiXiDA.Core.Domain";

    private const string CoreSource = """
        namespace PANiXiDA.Core.Domain.AggregateRoots { public interface IAggregateRoot { } }
        namespace PANiXiDA.Core.Domain.Entities { public interface IEntity { } }
        namespace PANiXiDA.Core.Domain.Identifiers { public interface IStronglyTypedId { } }
        namespace PANiXiDA.Core.Domain.ValueObjects { public abstract class ValueObject { } }
        namespace PANiXiDA.Core.Domain.Enumerations { public abstract class Enumeration<T> { } }
        """;

    private const string DomainSource = """
        using PANiXiDA.Core.Domain.AggregateRoots;
        using PANiXiDA.Core.Domain.Entities;
        using PANiXiDA.Core.Domain.Enumerations;
        using PANiXiDA.Core.Domain.Identifiers;
        using PANiXiDA.Core.Domain.ValueObjects;
        namespace Store.Sales.Domain
        {
            public sealed class Invoice : IAggregateRoot
            {
                public void Pay() { }
                internal static void Pay(int amount) { }
            }

            internal sealed class Line : IEntity { }
            internal readonly struct InvoiceId : IStronglyTypedId { }
            internal abstract class BaseAmount : ValueObject { }
            internal sealed class Amount : BaseAmount { }
            internal abstract class State<T> : Enumeration<T> { }
            internal sealed class Helper { }
        }
        namespace Store.Sales.Domain.Orders.States
        {
            internal sealed class Status : State<int> { }
        }
        """;

    internal static Assembly Domain { get; } = BuildDomain();

    internal static Assembly Foreign { get; } = Load(Compile("Foreign.Models", DomainSource + Environment.NewLine + CoreSource));

    private static Assembly BuildDomain()
    {
        var core = Compile(CoreName, CoreSource);
        Load(core);
        return Load(Compile(Module + ".Domain", DomainSource, MetadataReference.CreateFromImage(core)));
    }

    private static byte[] Compile(string name, string source, params MetadataReference[] references)
    {
        var compilation = CSharpCompilation.Create(name,
            [CSharpSyntaxTree.ParseText(source)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location), .. references],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));
        return stream.ToArray();
    }

    private static Assembly Load(byte[] image)
    {
        using var stream = new MemoryStream(image);
        return AssemblyLoadContext.Default.LoadFromStream(stream);
    }
}
