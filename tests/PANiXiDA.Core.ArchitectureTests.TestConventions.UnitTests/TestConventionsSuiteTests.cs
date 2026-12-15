namespace PANiXiDA.Core.ArchitectureTests.TestConventions.UnitTests;

public sealed class TestConventionsSuiteTests
{
    [Fact(DisplayName = "Discovery validates the project directory, root and profile")]
    public void Discover_WithInvalidArguments_Throws()
    {
        Should.Throw<ArgumentException>(() => TestConventionsSuite.Discover(" "));
        Should.Throw<ArgumentNullException>(() => TestConventionsSuite.Discover(".", null!));
        Should.Throw<ArgumentNullException>(() => TestConventionsSuite.Discover(".", "", null!));
    }
}
