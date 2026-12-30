using PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Validation;

public sealed class ModuleApiRulesTests
{
    private const string Contracts = "Orders.Contracts";
    private const string OtherContracts = "Shipping.Contracts";
    private const string Presentation = "Orders.Presentation";
    private const string OtherPresentation = "Shipping.Presentation";
    private const string Infrastructure = "Shipping.Infrastructure";
    private const string Source = "Api.cs";

    [Fact(DisplayName = "Inherited APIs count once per concrete class and contracts retain their assembly identity")]
    public async Task Validate_WithIndirectImplementations_MatchesOnlyPublicTopLevelApiInterfaces()
    {
        using var repository = new SampleRepository("Shop");
        repository.AddDependency(Presentation, Contracts);
        repository.AddDependency(OtherPresentation, OtherContracts);
        Write(repository, Contracts, """
            namespace Shared;
            public interface IOrdersApi;
            public interface IDerived : IOrdersApi;
            public abstract class Base<T> : IDerived;
            public interface IUppercaseAPI;
            public interface IGenericApi<T>;
            internal interface IHiddenApi;
            public class ContainerApi { public interface INestedApi; }
            """);
        Write(repository, Presentation, """
            namespace Custom;
            internal sealed class Orders : Shared.Base<int>, Shared.IOrdersApi;
            public abstract class AbstractOrders : Shared.IOrdersApi;
            public struct ValueOrders : Shared.IOrdersApi;
            internal sealed class External : System.IDisposable { public void Dispose() { } }
            """);
        Write(repository, OtherContracts, "namespace Shared; public interface IOrdersApi;");
        Write(repository, OtherPresentation, """
            public static class Container { private sealed class Shipping : Shared.IOrdersApi; }
            """);
        await repository.BuildAsync();

        repository.Discover().Validate(ArchitectureRule.ModuleApiImplementations).ShouldBeTrue();
    }

    [Fact(DisplayName = "Missing, misplaced and duplicate implementations are reported together across all modules and Host")]
    public async Task Validate_WithInvalidApis_ReportsEachContractAndItsOwningAssembly()
    {
        using var repository = new SampleRepository("Shop");
        repository.AddDependency(Presentation, Contracts);
        repository.AddDependency(OtherPresentation, Contracts);
        repository.AddDependency(Infrastructure, Contracts);
        Write(repository, Contracts, """
            namespace Orders;
            public interface IMissingApi;
            public interface IForeignApi;
            public interface ILayerApi;
            public interface IDuplicateApi;
            public interface IShadowedApi;
            public interface IHostedApi;
            """);
        Write(repository, Presentation, """
            namespace Orders;
            internal abstract class Missing : IMissingApi;
            internal sealed class First : IDuplicateApi;
            internal sealed class Second : IDuplicateApi;
            internal sealed class Valid : IShadowedApi;
            """);
        Write(repository, OtherPresentation, "internal sealed class Foreign : Orders.IForeignApi;");
        Write(repository, Infrastructure, """
            internal sealed class Misplaced : Orders.ILayerApi;
            internal sealed class Extra : Orders.IShadowedApi;
            """);
        File.WriteAllText(Path.Combine(repository.Host, Source), "internal sealed class Hosted : Orders.IHostedApi;");
        await repository.BuildAsync();

        var error = Should.Throw<InvalidOperationException>(() => repository.Discover().Validate(ArchitectureRule.ModuleApiImplementations));

        string[] names = ["Missing", "Foreign", "Layer", "Duplicate", "Shadowed", "Hosted"];
        error.Message.Split(Environment.NewLine).ShouldBe(names.Select(name =>
            $"Orders.I{name}Api must have exactly one implementation in Shop.Orders.Presentation."));
    }

    private static void Write(SampleRepository repository, string project, string source)
    {
        File.WriteAllText(Path.Combine(repository.ProjectDirectory(project), Source), source);
    }
}
