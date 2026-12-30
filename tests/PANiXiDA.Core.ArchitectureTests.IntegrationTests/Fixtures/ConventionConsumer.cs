using System.Xml.Linq;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;

internal static class ConventionConsumer
{
    private const string PresentationPackage = "PANiXiDA.Core.Presentation.Http";
    private const string PresentationVersion = "7.0.8";

    internal static void AddSolution(SampleRepository repository)
    {
        var solution = new XElement("Solution", Directory.EnumerateFiles(Path.Combine(repository.Root, "src"), "*.csproj",
            SearchOption.AllDirectories).Select(path => new XElement("Project",
                new XAttribute("Path", Path.GetRelativePath(repository.Root, path)))));
        solution.Save(Path.Combine(repository.Root, "Store.slnx"));
    }

    internal static void AddTests(SampleRepository repository)
    {
        File.WriteAllText(Path.Combine(repository.ProjectDirectory("Orders.Application"), "Handler.cs"), """
            using PANiXiDA.Core.Application.Messaging.EventBus.Handlers;
            using PANiXiDA.Core.Domain.DomainEvents;
            namespace Store.Orders.Application;

            public sealed class Handler : IEventHandler<DomainEvent>
            {
                public System.Threading.Tasks.Task HandleAsync(DomainEvent message, System.Threading.CancellationToken token)
                    => System.Threading.Tasks.Task.CompletedTask;
            }

            public sealed class Validator : FluentValidation.AbstractValidator<string>;
            """);

        var project = repository.ProjectFile("Orders.Presentation");
        var xml = XDocument.Load(project);
        xml.Root!.Add(new XElement("ItemGroup",
            new XElement("FrameworkReference", new XAttribute("Include", "Microsoft.AspNetCore.App")),
            new XElement("PackageReference", new XAttribute("Include", PresentationPackage),
                new XAttribute("VersionOverride", PresentationVersion), new XAttribute("ExcludeAssets", "analyzers"))));
        xml.Save(project);
        File.WriteAllText(Path.Combine(repository.ProjectDirectory("Orders.Presentation"), "Endpoint.cs"), """
            using Microsoft.AspNetCore.Builder;
            using PANiXiDA.Core.Presentation.Http.Endpoints;
            using Store.Orders.Presentation.Features.Orders;
            namespace Store.Orders.Presentation.Orders;

            internal sealed class Endpoint : IEndpoint<OrdersEndpoints>
            {
                public string Route => "/orders";
                public string Name => "Orders";
                public string Summary => "Orders";
                public void Map(EndpointMapBuilder builder)
                {
                    builder.MapGet(builder.Route, () => "Orders");
                }
            }
            """);

        File.WriteAllText(Path.Combine(repository.ProjectDirectory("Orders.Presentation"), "Groups.cs"), """
            using Asp.Versioning;
            using Microsoft.AspNetCore.Routing;
            using PANiXiDA.Core.Presentation.Http.Endpoints;
            namespace Store.Orders.Presentation.Features.Orders;

            internal sealed class OrdersEndpoints : IEndpointGroup
            {
                public string Route => "orders";
                public string Name => "Orders";
                public ApiVersion ApiVersion => new(1, 0);
                public void Map(IEndpointRouteBuilder endpoints) { }
            }
            """);

        Write("UnitTests/Application/HandlerTests.cs", "[Fact] public void HandleAsync_Should_Work() { }");
        Write("UnitTests/Application/ValidatorTests.cs", "[Theory] public void Validate_Should_Work() { }");
        Write("FunctionalTests/Presentation/Orders/EndpointTests.cs", string.Empty);
        Write("IntegrationTests/Infrastructure/Persistence/Features/Orders/Read/OrdersReadRepositoryTests.cs", """
            [Fact] public void ExistsByIdAsync_Should_Work() { }
            [Fact] public void AnyAsync_Should_Work() { }
            """);

        void Write(string relative, string body)
        {
            var path = Path.Combine(repository.Root, "tests", "Modules", "Orders", "Store.Orders." + relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, $"class Example {{ {body} }}");
        }
    }
}
