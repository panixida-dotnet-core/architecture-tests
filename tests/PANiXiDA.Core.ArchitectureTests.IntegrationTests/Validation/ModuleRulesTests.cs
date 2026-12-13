using PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Validation;

public sealed class ModuleRulesTests
{
    [Fact(DisplayName = "Modular requires two modules for isolation and never downgrades missing Contracts")]
    public void Validate_WithOneModule_UsesProfileRequirements()
    {
        using var repository = new SampleRepository("Incomplete", template: true);
        var suite = ArchitectureSuite.Discover(repository.Tests, repository.Output, profile: "Modular");

        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ModuleIsolation))
            .Message.ShouldContain("At least 2");
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ContractsReferences))
            .Message.ShouldContain("Incomplete.Orders.Contracts");
    }
}
