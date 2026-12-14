using PANiXiDA.Core.ArchitectureTests.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.UnitTests.Discovery;

public sealed class DirectProjectReferencesTests
{
    [Fact(DisplayName = "Only active direct compiler references to the exact project count")]
    public void Read_WithConditionalAndBuildOnlyItems_UsesEvaluatedPaths()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var project = Path.Combine(root.FullName, "Orders.Infrastructure.csproj");
            File.WriteAllText(project, """
                <Project>
                  <PropertyGroup>
                    <Configuration Condition="'$(Configuration)' == ''">Debug</Configuration>
                  </PropertyGroup>
                  <ItemGroup>
                    <ProjectReference Include="Orders.Application.csproj" Condition="'$(Configuration)' == 'Debug'" />
                    <ProjectReference Include="Orders.Domain.csproj" ReferenceOutputAssembly="false" />
                    <ProjectReference Include="Other.csproj" />
                    <ProjectReference Remove="Other.csproj" />
                    <ProjectReference Include="Sub/Orders.Domain.csproj" ReferenceOutputAssembly="true" />
                  </ItemGroup>
                </Project>
                """);

            var references = DirectProjectReferences.Read(project, "Release").Single().Paths;

            references.ShouldBe([Path.Combine(root.FullName, "Sub", "Orders.Domain.csproj")]);
            var defaults = DirectProjectReferences.Read(project, string.Empty).Single().Paths;
            defaults.ShouldContain(Path.Combine(root.FullName, "Orders.Application.csproj"));
            DirectProjectReferences.Read(project, "Debug").Single().Paths.ShouldBe(defaults);
        }
        finally
        {
            root.Delete(true);
        }
    }
}
