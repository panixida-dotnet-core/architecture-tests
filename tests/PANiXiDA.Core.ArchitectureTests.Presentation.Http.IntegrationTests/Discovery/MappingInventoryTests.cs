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
        const string generated = """
            namespace MODULE.Presentation.Features
            {
                internal sealed class GeneratedRead : IEndpoint<Group>
                {
                    public void Map(EndpointMapBuilder builder) => builder.MapGet();
                }
            }
            """;
        var module = repository.AddModule(declarations + Environment.NewLine + generated);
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
        var generatedDirectory = Directory.CreateDirectory(Path.Combine(source, "Generated"));
        File.WriteAllText(Path.Combine(generatedDirectory.FullName, "Read.cs"),
            "using PANiXiDA.Core.Presentation.Http.Endpoints;" + Environment.NewLine + generated.Replace("MODULE", module, StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(source, "Endpoint.cs"), endpoint);
        File.WriteAllText(Path.Combine(source, "Excluded.cs"), endpoint);
        var suite = PresentationHttpSuite.Discover(repository.Root);

        await suite.ValidateEndpointNamesAsync();
        File.Delete(solution);
        await suite.ValidateEndpointRoutesAsync();
        await suite.ValidateGroupAuthorizationAsync();
        await suite.ValidateHttpPipelineAsync();
    }

    [Fact(DisplayName = "Only the Host project may configure the Core HTTP pipeline even when no endpoints exist")]
    public async Task ValidateHttpPipelineAsync_WithRegistrationOutsideHost_ReportsCompiledCalls()
    {
        using var repository = new HttpRepository();
        var module = repository.AddModule(string.Empty, aggregate: false);
        var source = Path.Combine(repository.Root, "src");
        const string host = "Store.Host.csproj";
        var application = module + ".Application.csproj";
        File.WriteAllText(Path.Combine(repository.Root, "Store.slnx"), $"""
            <Solution>
              <Project Path="src/{host}" />
              <Project Path="src/{application}" />
            </Solution>
            """);
        AddProject(host, "Host.cs");
        AddProject(application, "Registration.cs");

        var suite = PresentationHttpSuite.Discover(repository.Root);

        var error = await Should.ThrowAsync<InvalidOperationException>(suite.ValidateHttpPipelineAsync);
        error.Message.ShouldContain("Registration.cs");
        error.Message.ShouldContain("AddHttp must be called from Host");
        error.Message.ShouldContain("UseHttp must be called from Host");
        error.Message.ShouldNotContain("Host.cs");
        await suite.ValidateEndpointRoutesAsync();

        void AddProject(string project, string file)
        {
            File.WriteAllText(Path.Combine(source, project), $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net10.0</TargetFramework>
                    <AssemblyName>PANiXiDA.Core.Presentation.Http</AssemblyName>
                    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
                  </PropertyGroup>
                  <ItemGroup><Compile Include="{file}" /></ItemGroup>
                </Project>
                """);
            File.WriteAllText(Path.Combine(source, file), """
                namespace PANiXiDA.Core.Presentation.Http.DependencyInjection;
                public static class ServiceCollectionExtensions
                {
                    public static void AddHttp() { }
                    public static void UseHttp() { }
                    public static void Configure()
                    {
                        AddHttp();
                        UseHttp();
                    }
                }
                """);
        }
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
