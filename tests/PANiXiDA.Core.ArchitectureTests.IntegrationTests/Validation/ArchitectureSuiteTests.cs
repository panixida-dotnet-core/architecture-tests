using PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Validation;

public sealed class ArchitectureSuiteTests
{
    [Fact(DisplayName = "All fourteen checks accept real assemblies using cross-module contracts and generated host references")]
    public async Task Validate_WithCompatibleAssemblies_AcceptsEveryRule()
    {
        using var repository = new SampleRepository("Allowed");
        repository.AddDependency("Orders.Infrastructure", "Shipping.Contracts");
        repository.AddDependency("Shipping.Presentation", "Orders.Contracts");
        repository.AddDependency("Orders.Application", "Orders.Domain");
        File.WriteAllText(Path.Combine(repository.Host, "Wolverine.g.cs"),
            "namespace Generated; public sealed class Handler { public Allowed.Orders.Contracts.Marker Message { get; set; } }");
        const string Generated = "namespace JasperFx.Generated; internal sealed class DiscoveredEventModels { public static DiscoveredEventModels Create() => new(); }";
        File.WriteAllText(Path.Combine(repository.Host, "Events.g.cs"), Generated);
        File.WriteAllText(Path.Combine(repository.ProjectDirectory("Orders.Infrastructure"), "Events.g.cs"), Generated);
        await repository.BuildAsync();

        var suite = repository.Discover();

        var rules = Enum.GetValues<ArchitectureRule>();
        rules.Length.ShouldBe(14);
        foreach (var rule in rules)
        {
            suite.Validate(rule).ShouldBeTrue();
        }

        Should.Throw<ArgumentOutOfRangeException>(() => suite.Validate((ArchitectureRule)int.MaxValue));
        File.Delete(Path.Combine(repository.Host, "Configurations", "Modules", "OrdersModuleConfiguration.cs"));
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.HostConfigurations))
            .Message.ShouldContain("OrdersModuleConfiguration.cs");
    }

    [Fact(DisplayName = "Compiled dependencies, missing configuration types and module isolation fail independently")]
    public async Task Validate_WithForbiddenDependencies_IdentifiesOffendingProjects()
    {
        using var repository = new SampleRepository("Forbidden");
        repository.AddDependency("Orders.Domain", "Shipping.Contracts");
        repository.AddDependency("Orders.Application", "Shipping.Domain");
        File.WriteAllText(Path.Combine(repository.Host, "Configurations", "Modules", "OrdersModuleConfiguration.cs"), "");
        await repository.BuildAsync();

        var suite = repository.Discover();

        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.DomainDependencies))
            .Message.ShouldContain("Contracts");
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ContractsConsumers));
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ModuleIsolation))
            .Message.ShouldContain("Forbidden.Shipping.Domain");
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.HostConfigurations))
            .Message.ShouldContain("must declare");
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ModuleReferences));
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ContractsReferenceConsumers));
        suite.Validate(ArchitectureRule.ApplicationDependencies).ShouldBeTrue();
    }

    [Fact(DisplayName = "The four-layer template reports inapplicable checks separately and still checks required layers")]
    public async Task Validate_WithTemplate_SkipsOnlyUnsupportedRules()
    {
        using var repository = new SampleRepository("Template", template: true);
        repository.AddDependency("Orders.Presentation", "Orders.Application");
        await repository.BuildAsync();

        var suite = repository.Discover();

        ArchitectureRule[] applicable =
        [
            ArchitectureRule.DomainDependencies, ArchitectureRule.ApplicationDependencies,
            ArchitectureRule.InfrastructureDependencies, ArchitectureRule.PresentationDependencies,
            ArchitectureRule.ModuleReferences, ArchitectureRule.ModuleCompleteness
        ];
        foreach (var rule in Enum.GetValues<ArchitectureRule>())
        {
            suite.Validate(rule).ShouldBe(applicable.Contains(rule), rule.ToString());
        }

        File.Delete(Path.Combine(repository.ProjectDirectory("Orders.Domain"), "Template.Orders.Domain.csproj"));
        Should.Throw<InvalidOperationException>(() => repository.Discover().Validate(ArchitectureRule.ModuleCompleteness))
            .Message.ShouldContain("Template.Orders.Domain");
    }
}
