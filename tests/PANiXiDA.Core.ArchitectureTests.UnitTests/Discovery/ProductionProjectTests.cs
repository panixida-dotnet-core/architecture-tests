using PANiXiDA.Core.ArchitectureTests.Discovery;
using PANiXiDA.Core.ArchitectureTests.Profiles;

namespace PANiXiDA.Core.ArchitectureTests.UnitTests.Discovery;

public sealed class ProductionProjectTests
{
    [Fact(DisplayName = "Discovery reads raw includes but ignores test projects, intermediates and imported or transitive edges")]
    public void Read_WithRawProjectItems_UsesDirectNonEmptyIncludesOnly()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(root.FullName, "Shop.Catalog.Infrastructure.csproj");
            File.WriteAllText(path, """
                <Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
                  <ItemGroup Condition="false">
                    <ProjectReference Include="..\Stock\Shop.Stock.Contracts.csproj" />
                    <ProjectReference Include="./other/../Shop.Common.csproj" />
                    <ProjectReference Include=" " />
                    <ProjectReference Include="./" />
                    <ProjectReference Remove="Ignored.csproj" />
                  </ItemGroup>
                  <Import Project="Directory.Build.targets" />
                </Project>
                """);
            File.WriteAllText(Path.Combine(root.FullName, "Shop.UnitTests.csproj"), "<Project />");
            File.WriteAllText(Path.Combine(root.FullName, "Other.csproj"), "<Project><IsTestProject> True </IsTestProject></Project>");
            File.WriteAllText(Path.Combine(root.CreateSubdirectory("obj").FullName, "Temp.csproj"), "<Project />");
            File.WriteAllText(Path.Combine(root.CreateSubdirectory("bin").FullName, "Temp.csproj"), "<Project />");

            var project = Repository.Discover(root.FullName).Single();

            project.Name.ShouldBe("Shop.Catalog.Infrastructure");
            project.Layer.ShouldBe(Layer.Infrastructure);
            project.Prefix.ShouldBe("Shop.Catalog");
            project.References.ShouldBe(["Shop.Stock.Contracts", "Shop.Common"]);
            ProductionProject.IdentifyLayer("Domain").ShouldBe(Layer.Other);
            ProductionProject.IdentifyLayer("Shop.1").ShouldBe(Layer.Other);
        }
        finally
        {
            root.Delete(true);
        }
    }
}
