using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;
using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests.Validation;

public sealed class MappingUniquenessTests
{
    private static readonly EndpointMapping First = new("Store.Sales.Get", ["GET", "HEAD"], "Read", "/Items/{id}", "1.0");

    [Fact(DisplayName = "Both checks reject an empty mapping inventory")]
    public void Validate_WithoutMappings_Throws()
    {
        Should.Throw<InvalidOperationException>(() => MappingUniqueness.Names([]));
        Should.Throw<InvalidOperationException>(() => MappingUniqueness.Routes([]));
    }

    [Fact(DisplayName = "Names are case sensitive and global across versions, methods and modules")]
    public void Names_WithMatchingNameOnAnotherRoute_ReportsBothEndpoints()
    {
        var second = new EndpointMapping("Store.Shipping.Get", ["POST"], "Read", "/Packages", "2.0");

        MappingUniqueness.Names([First, second with { Name = "read" }]);
        var error = Should.Throw<InvalidOperationException>(() => MappingUniqueness.Names([First, second]));

        error.Message.ShouldContain("Endpoint name 'Read' is used by Store.Sales.Get (GET,HEAD /Items/{id}), Store.Shipping.Get (POST /Packages)");
    }

    [Fact(DisplayName = "A shared path allows distinct versions or methods and ignores mappings without known methods")]
    public void Routes_WithDifferentKeys_Passes()
    {
        EndpointMapping[] mappings = [First, First with { Version = "2.0" }, First with { Methods = ["POST"] },
            First with { Methods = [] }];

        Should.NotThrow(() => MappingUniqueness.Routes(mappings));
    }

    [Fact(DisplayName = "An overlapping method and full path conflict regardless of case or endpoint name")]
    public void Routes_WithMatchingKeyInAnotherModule_ReportsBothEndpoints()
    {
        var second = new EndpointMapping("Store.Shipping.Get", ["head"], "Other", "/items/{ID}", "1.0");

        var error = Should.Throw<InvalidOperationException>(() => MappingUniqueness.Routes([First, second]));

        error.Message.ShouldContain("Endpoint route '1.0|HEAD|/Items/{id}' is used by Store.Sales.Get, Store.Shipping.Get");
    }
}
