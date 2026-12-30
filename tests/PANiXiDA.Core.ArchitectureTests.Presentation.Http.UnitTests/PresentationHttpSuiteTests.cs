using PANiXiDA.Core.ArchitectureTests.Presentation.Http.Discovery;

namespace PANiXiDA.Core.ArchitectureTests.Presentation.Http.UnitTests;

public sealed class PresentationHttpSuiteTests
{
    [Fact(DisplayName = "Invalid root and profile arguments fail before repository discovery")]
    public void Discover_WithInvalidArguments_Throws()
    {
        Should.Throw<ArgumentException>(() => PresentationHttpSuite.Discover(" "));
        Should.Throw<ArgumentNullException>(() => PresentationHttpSuite.Discover(".", null!));
        Should.Throw<ArgumentNullException>(() => PresentationHttpSuite.Discover(".", "", null!));
    }

    [Fact(DisplayName = "A module without aggregates requires no endpoint groups")]
    public void ValidateEndpointGroups_WithoutAggregates_Passes()
    {
        var suite = new PresentationHttpSuite([new PresentationModule("Store.Directory.Presentation", [], [])], ".", []);

        suite.ValidateEndpointGroups();
    }
}
