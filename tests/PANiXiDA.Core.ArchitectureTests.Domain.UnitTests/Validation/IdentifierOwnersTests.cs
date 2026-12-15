using PANiXiDA.Core.ArchitectureTests.Domain.Validation;

namespace PANiXiDA.Core.ArchitectureTests.Domain.UnitTests.Validation;

public sealed class IdentifierOwnersTests
{
    [Fact(DisplayName = "No declared identifiers means there are no missing owners")]
    public void Missing_WithoutIdentifiers_ReturnsNoViolations()
    {
        IdentifierOwners.Missing([]).ShouldBeEmpty();
        IdentifierOwners.Missing([typeof(string), typeof(int), typeof(List<int>)]).ShouldBeEmpty();
    }
}
