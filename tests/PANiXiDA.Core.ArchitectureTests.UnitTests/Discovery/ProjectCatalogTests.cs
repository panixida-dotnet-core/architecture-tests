using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.UnitTests.Discovery;

public sealed class ProjectCatalogTests
{
    private static readonly string[] TemplateProjects =
        ["Shop.Host", "Shop.A.Application", "Shop.A.Infrastructure", "Shop.A.Domain", "Shop.A.Presentation"];

    [Fact(DisplayName = "A single outer layer identifies a module and reports its missing Contracts project")]
    public void Discover_WithoutAnAnchorLayer_StillRequiresEveryLayer()
    {
        var catalog = new ProjectCatalog(
            [Project("Shop.Host"), Project("Shop.Common"), Project("Shop.A.Presentation")],
            ArchitectureProfile.Modular);

        catalog.Modules.ShouldBe(["Shop.A"]);
        Should.Throw<InvalidOperationException>(() => catalog.ArchitecturalProjects().ToArray())
            .Message.ShouldContain("Shop.A.Contracts");
    }

    [Fact(DisplayName = "Empty discovery and absent host or common projects fail explicitly")]
    public void Discover_WithInvalidLayout_Fails()
    {
        Should.Throw<InvalidOperationException>(() => new ProjectCatalog([], ArchitectureProfile.Modular));
        var missingHost = new ProjectCatalog([Project("Shop.A.Contracts")], ArchitectureProfile.Modular);
        Should.Throw<InvalidOperationException>(() => missingHost.Host);
        var missingCommon = new ProjectCatalog([Project("Shop.Host"), Project("Shop.A.Domain")], ArchitectureProfile.Modular);
        Should.Throw<InvalidOperationException>(() => missingCommon.Common).Message.ShouldContain("Shop.Common");
    }

    [Fact(DisplayName = "An explicit profile can inspect a single four-layer module without Common")]
    public void Discover_WithTemplate_RequiresOnlyDeclaredProjects()
    {
        var projects = TemplateProjects.Select(Project).ToArray();

        var catalog = new ProjectCatalog(projects, ArchitectureProfile.Template);

        catalog.ArchitecturalProjects().Count().ShouldBe(projects.Length);
    }

    private static ProductionProject Project(string name)
    {
        return new ProductionProject(name + ".csproj", ".", ProductionProject.IdentifyLayer(name), []);
    }
}
