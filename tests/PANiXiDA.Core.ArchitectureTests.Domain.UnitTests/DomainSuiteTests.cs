namespace PANiXiDA.Core.ArchitectureTests.Domain.UnitTests;

public sealed class DomainSuiteTests
{
    [Fact(DisplayName = "Discovery rejects invalid inputs before reading the repository")]
    public void Discover_WithInvalidInputs_Throws()
    {
        Should.Throw<ArgumentException>(() => DomainSuite.Discover(" "));
        Should.Throw<ArgumentNullException>(() => DomainSuite.Discover(".", null!));
        Should.Throw<ArgumentNullException>(() => DomainSuite.Discover(".", "", null!));
    }
}
