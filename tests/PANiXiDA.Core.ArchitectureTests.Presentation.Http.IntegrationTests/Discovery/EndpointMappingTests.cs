using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.IntegrationTests.Fixtures;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.IntegrationTests.Discovery;

public sealed class EndpointMappingTests
{
    [Fact(DisplayName = "Explicit interface metadata and non-public constructors produce normalized routes in source order")]
    public void Bind_WithCompiledEndpoints_UsesGroupAndEndpointMetadata()
    {
        using var repository = new HttpRepository();
        var module = repository.AddModule("""
            namespace MODULE.Presentation
            {
                internal sealed class Group : IEndpointGroup
                {
                    private Group() { }
                    string IEndpointGroup.ApiVersion => "2.0";
                }
                internal sealed class Read : IEndpoint<Group>
                {
                    private Read() { }
                    string IEndpoint.Route => "/{id}//";
                }
            }
            """);
        var endpoint = module + ".Presentation.Read";
        MappingSource[] sources = [new(endpoint, 10, ["POST"], "Post"), new(endpoint, 2, ["GET"], null)];
        var assembly = System.Reflection.Assembly.Load(module + ".Presentation");
        var presentation = new PresentationModule(assembly.GetName().Name!, [], []) { Endpoints = [assembly.GetType(endpoint)!] };

        var mappings = MappingInventory.Bind(sources, [presentation], [], [endpoint]).Select(EndpointMapping.Create).ToArray();

        mappings.Select(mapping => mapping.Name).ShouldBe(["List", "Post"]);
        mappings.ShouldAllBe(mapping => mapping.Route == "/Orders/{id}" && mapping.Version == "2.0");
    }

    [Fact(DisplayName = "An endpoint must declare a group and allow construction")]
    public void Create_WithInvalidEndpoint_FailsDiscovery()
    {
        using var repository = new HttpRepository();
        var module = repository.AddModule("""
            namespace MODULE.Presentation
            {
                internal sealed class Group : IEndpointGroup { }
                internal sealed class Missing : IEndpoint { }
                internal sealed class Parameterized : IEndpoint<Group> { internal Parameterized(int number) { } }
            }
            """);
        var assembly = System.Reflection.Assembly.Load(module + ".Presentation");
        var source = new MappingSource("Read", 0, [], null);

        var groups = new Dictionary<string, string[]> { [module + ".Presentation.Group"] = ["AllowAnonymous()"] };
        Should.Throw<InvalidOperationException>(() => BoundMapping.Bind(source, assembly.GetType(module + ".Presentation.Missing")!, groups))
            .Message.ShouldContain("IEndpoint<TGroup>");
        var bound = BoundMapping.Bind(source, assembly.GetType(module + ".Presentation.Parameterized")!, groups);
        bound.GroupAuthorization.ShouldBe(["AllowAnonymous()"]);
        Should.Throw<MissingMethodException>(() => EndpointMapping.Create(bound));
    }
}
