using System.Xml.Linq;
using PANiXiDA.Core.ArchitectureTests.IntegrationTests.Fixtures;
using PANiXiDA.Core.ArchitectureTests.Validation;

namespace PANiXiDA.Core.ArchitectureTests.IntegrationTests.Validation;

public sealed class ProjectReferenceRulesTests
{
    [Theory(DisplayName = "A module needs every direct edge even when another project supplies a transitive path")]
    [InlineData("Application", "Domain", false)]
    [InlineData("Infrastructure", "Domain", false)]
    [InlineData("Infrastructure", "Application", false)]
    [InlineData("Presentation", "Application", false)]
    [InlineData("Infrastructure", "Application", true)]
    public void Validate_WithMissingDirectReference_NamesBothProjects(string source, string target, bool template)
    {
        using var repository = new SampleRepository("App", template);
        repository.RemoveReference($"Orders.{source}", $"Orders.{target}");

        var error = Should.Throw<InvalidOperationException>(() => repository.Discover().Validate(ArchitectureRule.ModuleReferences));

        error.Message.ShouldBe($"App.Orders.{source} must directly reference App.Orders.{target}.");
    }

    [Fact(DisplayName = "Every inner target framework must supply its own required references")]
    public void Validate_WithFrameworkConditions_IdentifiesTheMissingInnerReference()
    {
        using var repository = new SampleRepository("App", template: true);
        var path = repository.ProjectFile("Orders.Application");
        var project = XDocument.Load(path);
        project.Root!.AddFirst(new XElement("PropertyGroup",
            new XElement("TargetFramework", string.Empty),
            new XElement("TargetFrameworks", "net9.0;net10.0")));
        var reference = project.Descendants("ProjectReference").Single();
        reference.SetAttributeValue("Condition", "'$(TargetFramework)' != ''");
        project.Save(path);

        repository.Discover().Validate(ArchitectureRule.ModuleReferences).ShouldBeTrue();

        reference.SetAttributeValue("Condition", "'$(TargetFramework)' == 'net10.0'");
        project.Save(path);
        var error = Should.Throw<InvalidOperationException>(() => repository.Discover().Validate(ArchitectureRule.ModuleReferences));
        error.Message.ShouldBe("App.Orders.Application must directly reference App.Orders.Domain for net9.0.");
    }

    [Fact(DisplayName = "A successful build with a transitive Domain dependency still needs a direct Infrastructure reference")]
    public async Task Validate_WithTransitiveCompilerReference_FailsDespiteSuccessfulBuild()
    {
        using var repository = new SampleRepository("App", template: true);
        repository.RemoveReference("Orders.Infrastructure", "Orders.Domain");
        File.WriteAllText(Path.Combine(repository.ProjectDirectory("Orders.Infrastructure"), "Dependency.cs"),
            "namespace App.Orders.Infrastructure; public sealed class Dependency { public App.Orders.Domain.Marker Value { get; set; } }");
        await repository.BuildAsync();
        var suite = ArchitectureSuite.Discover(repository.Tests, repository.Output, "", "", "Debug");

        var error = Should.Throw<InvalidOperationException>(() => suite.Validate(ArchitectureRule.ModuleReferences));

        error.Message.ShouldBe("App.Orders.Infrastructure must directly reference App.Orders.Domain.");
    }

    [Fact(DisplayName = "A same-named project outside the module cannot supply a required edge")]
    public void Validate_WithSameNameAtDifferentPath_RejectsTheSubstitute()
    {
        using var repository = new SampleRepository("App", template: true);
        var source = repository.ProjectFile("Orders.Presentation");
        var target = Path.Combine(repository.Root, "App.Orders.Application.csproj");
        File.WriteAllText(target, "<Project />");
        var project = XDocument.Load(source);
        project.Descendants("ProjectReference").Single().SetAttributeValue("Include", target);
        project.Save(source);

        var error = Should.Throw<InvalidOperationException>(() => repository.Discover().Validate(ArchitectureRule.ModuleReferences));

        error.Message.ShouldContain("App.Orders.Presentation must directly reference App.Orders.Application.");
    }

    [Fact(DisplayName = "A different module cannot replace a required reference to the module's own layer")]
    public void Validate_WithForeignApplication_ReportsMissingAndForbiddenTargets()
    {
        using var repository = new SampleRepository("App");
        var path = repository.ProjectFile("Orders.Infrastructure");
        File.WriteAllText(path, File.ReadAllText(path).Replace("Orders.Application", "Shipping.Application", StringComparison.Ordinal));

        var error = Should.Throw<InvalidOperationException>(() => repository.Discover().Validate(ArchitectureRule.ModuleReferences));

        error.Message.ShouldContain("App.Orders.Infrastructure must directly reference App.Orders.Application.");
        error.Message.ShouldContain("App.Orders.Infrastructure must not reference App.Shipping.Application.");
    }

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
