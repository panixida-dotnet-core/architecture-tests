using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace PANiXiDA.Core.ArchitectureTests.TestConventions.IntegrationTests.Fixtures;

internal static class ModuleAssemblies
{
    internal const string Module = "Store.Sales";

    internal static Assembly Application { get; } = Build();

    private static Assembly Build()
    {
        var validation = Compile("FluentValidation", "namespace FluentValidation; public interface IValidator<T> { }");
        var core = Compile("PANiXiDA.Core.Application", """
            namespace PANiXiDA.Core.Application.Messaging.Mediator.Handlers
            {
                public interface IRequest { void Handle(); }
                public interface ICommandHandler<T, R> : IRequest { void Handle(T value); }
                public interface IQueryHandler<T, R> : IRequest { }
            }
            namespace PANiXiDA.Core.Application.Messaging.EventBus.Handlers
            {
                public interface IEventHandler<T> { }
            }
            namespace PANiXiDA.Core.Application.Querying.Sorting
            {
                public abstract class SortingParametersValidator : FluentValidation.IValidator<int> { }
            }
            """, validation);
        var http = Compile("PANiXiDA.Core.Presentation.Http", "namespace PANiXiDA.Core.Presentation.Http.Endpoints; public interface IEndpoint { }");
        var application = Compile(Module + ".Application", """
            using PANiXiDA.Core.Application.Messaging.Mediator.Handlers;
            using PANiXiDA.Core.Application.Messaging.EventBus.Handlers;
            using PANiXiDA.Core.Application.Querying.Sorting;
            namespace Store.Sales.Application;
            public sealed class Handler : ICommandHandler<int, int>, IQueryHandler<int, int>, IEventHandler<int>
            {
                public void Handle() { }
                public void Handle(int value) { }
                public void Extra() { }
            }
            public abstract class BaseValidator : FluentValidation.IValidator<string> { }
            public sealed class Validator : BaseValidator { }
            public sealed class SortValidator : SortingParametersValidator { }
            public interface IStore { void Save(); }
            public sealed class Other : System.IDisposable { public void Dispose() { } }
            """, validation, core);
        Compile(Module + ".Infrastructure", """
            namespace Store.Sales.Infrastructure.Data;
            public sealed class Cache : Store.Sales.Application.IStore { public void Save() { } }
            public sealed class Helper : System.IDisposable { public void Dispose() { } }
            """, application);
        Compile(Module + ".Presentation", """
            namespace Store.Sales.Presentation.Orders;
            public interface ICustom : PANiXiDA.Core.Presentation.Http.Endpoints.IEndpoint { }
            public abstract class BaseEndpoint : ICustom { }
            public sealed class Submit : BaseEndpoint { }
            public sealed class Other : System.IDisposable { public void Dispose() { } }
            """, http);
        return application.Assembly;
    }

    private static (Assembly Assembly, MetadataReference Reference) Compile(string name, string source,
        params (Assembly Assembly, MetadataReference Reference)[] references)
    {
        var compilation = CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(source)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location), .. references.Select(item => item.Reference)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        result.Success.ShouldBeTrue(string.Join(Environment.NewLine, result.Diagnostics));
        stream.Position = 0;
        return (AssemblyLoadContext.Default.LoadFromStream(stream), MetadataReference.CreateFromImage(stream.ToArray()));
    }
}
