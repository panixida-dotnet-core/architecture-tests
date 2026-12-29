using PANiXiDA.Core.Application.Querying.Pagination;

namespace PANiXiDA.Core.ArchitectureTests.Application.IntegrationTests;

public sealed class ApplicationSuiteTests
{
    [Fact(DisplayName = "Queries from the executing test assembly stay outside the production inventory")]
    public void Discover_WithRunnerManifest_IgnoresTestQueries()
    {
        var suite = ApplicationSuite.Discover(typeof(ApplicationSuiteTests).Assembly);

        Should.NotThrow(() => suite.ValidateQueryValidators(typeof(PaginationParameters)));
    }
}
