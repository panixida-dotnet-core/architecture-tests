using PANiXiDA.Core.ArchitectureTests.Presentation.Http.IntegrationTests.Fixtures;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.IntegrationTests;

public sealed class PresentationHttpSuiteTests
{
    private const string Group = """
        namespace MODULE.Presentation.Features.Orders { internal sealed class OrdersEndpoints : IEndpointGroup { } }
        """;

    [Fact(DisplayName = "A matching group is discovered from metadata without a physical source file")]
    public void ValidateEndpointGroups_WithGroupAndEmptyModule_Passes()
    {
        using var repository = new HttpRepository();
        repository.AddModule(Group);
        repository.AddModule(string.Empty, aggregate: false);

        PresentationHttpSuite.Discover(repository.Root).ValidateEndpointGroups();
    }

    [Fact(DisplayName = "An abstract group, a lookalike and a group in another module cannot replace a missing group")]
    public void ValidateEndpointGroups_WithMismatchedDeclarations_FailsForTheOwningModule()
    {
        using var repository = new HttpRepository();
        var module = repository.AddModule("""
            namespace MODULE.Presentation.Features.Orders { internal abstract class OrdersEndpoints : IEndpointGroup { } }
            namespace MODULE.Presentation.Wrong { internal sealed class OrdersEndpoints : IEndpointGroup { } }
            """);
        repository.AddModule(Group, aggregate: false);
        var suite = PresentationHttpSuite.Discover(repository.Root);

        Should.Throw<InvalidOperationException>(suite.ValidateEndpointGroups).Message
            .ShouldContain(module + ".Presentation.Features.Orders.OrdersEndpoints");
    }

    [Fact(DisplayName = "A type with the expected name still needs the HTTP group interface")]
    public void ValidateEndpointGroups_WithoutGroupMarker_Fails()
    {
        using var repository = new HttpRepository();
        repository.AddModule(Group.Replace(" : IEndpointGroup", string.Empty, StringComparison.Ordinal));

        Should.Throw<InvalidOperationException>(() =>
            PresentationHttpSuite.Discover(repository.Root).ValidateEndpointGroups()).Message.ShouldContain("found 0");
    }

    [Fact(DisplayName = "Module completeness follows the selected four or five layer profile")]
    public void ValidateEndpointGroups_WithoutContracts_OnlyIncludesTemplateModules()
    {
        using var repository = new HttpRepository();
        repository.AddModule(Group, contracts: false);

        PresentationHttpSuite.Discover(repository.Root, profile: "Template").ValidateEndpointGroups();
        Should.Throw<InvalidOperationException>(() =>
            PresentationHttpSuite.Discover(repository.Root, profile: "Modular").ValidateEndpointGroups()).Message.ShouldContain("No aggregate roots");
    }
}
