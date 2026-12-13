using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.UnitTests.Profiles;

public sealed class ArchitectureProfileTests
{
    [Fact(DisplayName = "The template layout selects four layers even before any projects are created")]
    public void Select_WhenOnlyTemplateDirectoryExists_UsesFourLayers()
    {
        var source = Directory.CreateTempSubdirectory();
        try
        {
            source.CreateSubdirectory("Module");

            var profile = ArchitectureProfile.Select(source.FullName, "");

            profile.RequiredLayers.ShouldBe([Layer.Domain, Layer.Application, Layer.Infrastructure, Layer.Presentation]);
            profile.RequiresCommon.ShouldBeFalse();
            profile.MinimumModules.ShouldBe(1);
            profile.ConfigurationNamespace.ShouldBeNull();
        }
        finally
        {
            source.Delete(true);
        }
    }

    [Theory(DisplayName = "An unknown or ambiguous layout keeps the full modular requirements")]
    [InlineData(false)]
    [InlineData(true)]
    public void Select_WithoutUnambiguousTemplateMarker_RequiresContracts(bool both)
    {
        var source = Directory.CreateTempSubdirectory();
        try
        {
            if (both)
            {
                source.CreateSubdirectory("Module");
                source.CreateSubdirectory("Modules");
            }

            var profile = ArchitectureProfile.Select(source.FullName, "");

            profile.RequiredLayers.ShouldContain(Layer.Contracts);
            profile.RequiresCommon.ShouldBeTrue();
            profile.MinimumModules.ShouldBe(2);
            profile.ConfigurationNamespace.ShouldBe("Configurations.Modules");
        }
        finally
        {
            source.Delete(true);
        }
    }

    [Fact(DisplayName = "Module configuration names and paths are derived from the host and the short module name")]
    public void ConfigurationFor_WithNestedModulePrefix_UsesHostSourceLocation()
    {
        var host = new ProductionProject("Shop.Host.csproj", "src", Layer.Host, []);

        var (type, path) = ArchitectureProfile.Modular.ConfigurationFor(host, "Shop.Sales.Orders");

        type.ShouldBe("Shop.Host.Configurations.Modules.OrdersModuleConfiguration");
        path.ShouldBe(Path.Combine("src", "Shop.Host", "Configurations", "Modules", "OrdersModuleConfiguration.cs"));
    }

    [Fact(DisplayName = "Explicit profiles override layout detection and unsupported names fail")]
    public void Select_WithExplicitName_RespectsSelection()
    {
        ArchitectureProfile.Select(".", "Modular").ShouldBeSameAs(ArchitectureProfile.Modular);
        ArchitectureProfile.Select(".", "Template").ShouldBeSameAs(ArchitectureProfile.Template);
        Should.Throw<ArgumentException>(() => ArchitectureProfile.Select(".", "Unknown"));
    }
}
