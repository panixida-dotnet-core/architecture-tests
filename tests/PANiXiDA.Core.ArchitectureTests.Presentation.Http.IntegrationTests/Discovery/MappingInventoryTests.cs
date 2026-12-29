using PANiXiDA.Core.ArchitectureTests.Presentation.Http.IntegrationTests.Fixtures;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.IntegrationTests.Discovery;

public sealed class MappingInventoryTests
{
    [Fact(DisplayName = "All mapping checks share the first solution snapshot and read only compiled source documents")]
    public async Task DiscoverAsync_WithSolution_UsesOneSnapshot()
    {
        using var repository = new HttpRepository();
        const string declarations = """
            namespace MODULE.Presentation.Features
            {
                internal sealed class Group : IEndpointGroup { }
                internal sealed class Read : IEndpoint<Group>
                {
                    public void Map(EndpointMapBuilder builder) => builder.MapGet();
                }
            }
            """;
        var module = repository.AddModule(declarations);
        var project = module + ".Presentation.csproj";
        var source = Path.Combine(repository.Root, "src");
        var solution = Path.Combine(repository.Root, "Store.slnx");
        File.WriteAllText(solution, $"""<Solution><Project Path="src/{project}" /></Solution>""");
        File.WriteAllText(Path.Combine(source, project), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <ItemGroup><Compile Remove="Excluded.cs" Condition="'$(Configuration)' == 'Debug'" /></ItemGroup>
            </Project>
            """);
        File.WriteAllText(Path.Combine(source, "Contracts.cs"), HttpRepository.Contracts);
        var endpoint = "using PANiXiDA.Core.Presentation.Http.Endpoints;" + Environment.NewLine
            + declarations.Replace("MODULE", module, StringComparison.Ordinal);
        File.WriteAllText(Path.Combine(source, "Endpoint.cs"), endpoint);
        File.WriteAllText(Path.Combine(source, "Excluded.cs"), endpoint);
        var suite = PresentationHttpSuite.Discover(repository.Root);

        await suite.ValidateEndpointNamesAsync();
        File.Delete(solution);
        await suite.ValidateEndpointRoutesAsync();
        await suite.ValidateGroupAuthorizationAsync();
    }

    [Fact(DisplayName = "Missing or ambiguous root solutions fail mapping discovery")]
    public async Task DiscoverAsync_WithoutSingleSolution_Throws()
    {
        using var repository = new HttpRepository();
        repository.AddModule(string.Empty);

        await Should.ThrowAsync<InvalidOperationException>(PresentationHttpSuite.Discover(repository.Root).ValidateEndpointNamesAsync);
        File.WriteAllText(Path.Combine(repository.Root, "A.slnx"), "<Solution />");
        File.WriteAllText(Path.Combine(repository.Root, "B.slnx"), "<Solution />");
        await Should.ThrowAsync<InvalidOperationException>(PresentationHttpSuite.Discover(repository.Root).ValidateEndpointRoutesAsync);
    }
}
