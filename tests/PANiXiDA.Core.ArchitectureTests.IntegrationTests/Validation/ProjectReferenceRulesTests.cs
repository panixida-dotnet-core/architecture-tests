using PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Validation;

public sealed class ProjectReferenceRulesTests
{
    [Fact(DisplayName = "Raw forbidden includes fail before compilation even if unused or conditional")]
    public void Validate_WithUnusedReferences_ReportsDirectEdges()
    {
        using var repository = new SampleRepository("Raw");
        var contracts = repository.ProjectDirectory("Orders.Contracts");
        File.WriteAllText(Path.Combine(contracts, "Raw.Orders.Contracts.csproj"), """
            <Project>
              <ItemGroup Condition="false">
                <ProjectReference Include="..\Raw.Shipping.Contracts\Raw.Shipping.Contracts.csproj" />
                <ProjectReference Include="../../Raw.Common/Raw.Common.csproj" />
              </ItemGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(repository.Root, "src", "Raw.Common", "Raw.Common.csproj"), """
            <Project>
              <ItemGroup>
                <ProjectReference Include="../Tools/Outside.csproj" />
              </ItemGroup>
            </Project>
            """);

        var suite = repository.Discover();

        var error = Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ContractsReferences));
        error.Message.ShouldContain("Raw.Common");
        error.Message.ShouldContain("Raw.Shipping.Contracts");
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.CommonReferences)).Message.ShouldContain("Outside");
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ContractsReferenceConsumers));
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ModuleReferences));
    }

    [Fact(DisplayName = "An allowed final project in an Include list cannot hide a forbidden dependency")]
    public void Validate_WithMultipleProjectsInOneInclude_ReportsOnlyForbiddenReferences()
    {
        using var repository = new SampleRepository("App");
        var directory = repository.ProjectDirectory("Orders.Application");
        File.WriteAllText(Path.Combine(directory, "App.Orders.Application.csproj"), """
            <Project>
              <ItemGroup>
                <ProjectReference Include="../App.Shipping.Infrastructure/App.Shipping.Infrastructure.csproj;..\App.Orders.Domain\App.Orders.Domain.csproj" />
              </ItemGroup>
            </Project>
            """);

        var suite = repository.Discover();

        var error = Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ModuleReferences));
        error.Message.ShouldContain("App.Shipping.Infrastructure");
        error.Message.ShouldNotContain("App.Orders.Domain");
    }

    [Fact(DisplayName = "Host is unrestricted while other production projects cannot consume contracts")]
    public void Validate_WithAdditionalProductionProject_DistinguishesHostAndTests()
    {
        using var repository = new SampleRepository("App");
        const string Project = """
            <Project>
              <ItemGroup>
                <ProjectReference Include="../Modules/App.Orders.Contracts/App.Orders.Contracts.csproj" />
                <ProjectReference Include="../Modules/App.Orders.Domain/App.Orders.Domain.csproj" />
              </ItemGroup>
            </Project>
            """;
        File.WriteAllText(Path.Combine(repository.Host, "App.Host.csproj"), Project);
        File.WriteAllText(Path.Combine(repository.Root, "src", "App.UnitTests.csproj"), Project);
        var suite = repository.Discover();

        suite.Validate(ArchitectureRule.ContractsReferenceConsumers).ShouldBeTrue();
        suite.Validate(ArchitectureRule.ModuleReferences).ShouldBeTrue();

        File.WriteAllText(Path.Combine(repository.Root, "src", "App.Tools.csproj"), Project);
        Should.Throw<InvalidOperationException>(() => repository.Discover().Validate(ArchitectureRule.ContractsReferenceConsumers))
            .Message.ShouldContain("App.Tools");
    }
}
