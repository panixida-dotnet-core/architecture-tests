using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.Application.Querying.Sorting;

namespace PANiXiDA.Core.ArchitectureTests.Application.UnitTests;

public sealed class ApplicationSuiteTests
{
    [Fact(DisplayName = "Discovery and validation reject invalid inputs")]
    public void ValidateQueryValidators_WithInvalidArguments_Throws()
    {
        var suite = new ApplicationSuite([]);

        Should.Throw<ArgumentNullException>(() => ApplicationSuite.Discover(null!));
        Should.Throw<ArgumentNullException>(() => suite.ValidateQueryValidators(null!));
        Should.Throw<ArgumentException>(() => suite.ValidateQueryValidators(typeof(string)));
    }

    [Fact(DisplayName = "Empty query inventories and unrelated properties require no validators")]
    public void ValidateQueryValidators_WithoutApplicableQueries_Passes()
    {
        var suite = new ApplicationSuite([typeof(string)]);

        Should.NotThrow(() => suite.ValidateQueryValidators(typeof(PaginationParameters)));
        Should.NotThrow(() => new ApplicationSuite([]).ValidateQueryValidators(typeof(SortingParameters)));
    }
}
