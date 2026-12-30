using PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Validation;

public sealed class ModuleRulesTests
{
    [Theory(DisplayName = "Each layer must belong to the root solution even when its project and assembly remain on disk")]
    [InlineData(false, "slnx", "Infrastructure")]
    [InlineData(true, "slnx", "Domain")]
    [InlineData(true, "sln", "Infrastructure")]
    public async Task Validate_WithExcludedLayer_ReportsItsProjectAndSolution(bool template, string format, string layer)
    {
        using var repository = new SampleRepository("Shop", template);
        var solution = $"Shop.{format}";
        await DotNet.RunAsync(repository.Root, "new", "sln", "--name", "Shop", "--format", format);
        var projects = Directory.GetFiles(Path.Combine(repository.Root, "src"), "*.csproj", SearchOption.AllDirectories);
        await DotNet.RunAsync(repository.Root, ["sln", solution, "add", "--in-root", .. projects]);
        await repository.BuildAsync();

        repository.Discover().Validate(ArchitectureRule.ModuleCompleteness).ShouldBeTrue();
        var project = repository.ProjectFile($"Orders.{layer}");
        await DotNet.RunAsync(repository.Root, "sln", solution, "remove", project);

        File.Exists(project).ShouldBeTrue();
        var error = Should.Throw<InvalidOperationException>(() => repository.Discover().Validate(ArchitectureRule.ModuleCompleteness));
        error.Message.ShouldContain($"Shop.Orders.{layer}");
        error.Message.ShouldContain(solution);
    }

    [Fact(DisplayName = "One module skips isolation without relaxing the Contracts requirement")]
    public void Validate_WithOneModule_UsesProfileRequirements()
    {
        using var repository = new SampleRepository("Incomplete", template: true);
        var suite = ArchitectureSuite.Discover(repository.Tests, repository.Output, profile: "Modular");

        suite.Validate(ArchitectureRule.ModuleIsolation).ShouldBeFalse();
        Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ContractsReferences))
            .Message.ShouldContain("Incomplete.Orders.Contracts");
    }
}
