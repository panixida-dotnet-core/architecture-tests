using PANiXiDA.Core.Application.Messaging.Mediator.Contracts;
using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.Application.Querying.Sorting;
using PANiXiDA.Core.ArchitectureTests.Application.Discovery;
using PANiXiDA.Core.ResultPattern;

namespace PANiXiDA.Core.ArchitectureTests.Application.IntegrationTests.Discovery;

public sealed class QueryTypesTests
{
    [Fact(DisplayName = "Only production project libraries contribute queries including those outside Application")]
    public void Discover_WithManifest_LoadsProductionProjects()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            const string assembly = "Shop.Tests";
            File.Copy(typeof(QueryTypesTests).Assembly.Location, Path.Combine(directory.FullName, "Shop.Orders.Infrastructure.dll"));
            File.WriteAllText(Path.Combine(directory.FullName, assembly + ".deps.json"), """
                {
                  "libraries": {
                    "Shop.Tests/1": { "type": "project" },
                    "Shop.Tools/1": { "type": "project" },
                    "Shop.Missing.Application/1": { "type": "package" },
                    "Shop.Empty.Domain/1": {},
                    "Shop.Orders.Infrastructure/1": { "type": "project" }
                  }
                }
                """);

            var queries = QueryTypes.Discover(directory.FullName, assembly);

            queries.ShouldBe([typeof(Search), typeof(BaseQuery), typeof(IDerivedQuery)], ignoreOrder: true);
            var suite = new ApplicationSuite(queries);
            Should.Throw<InvalidOperationException>(() => suite.ValidateQueryValidators(typeof(PaginationParameters)))
                .Message.ShouldContain("missing IValidator<Search>");
        }
        finally
        {
            directory.Delete(true);
        }
    }

    private abstract class BaseQuery : IQuery<Result>;
    private interface IDerivedQuery : IQuery<Result>;

    private sealed record Search(PaginationParameters PaginationParameters, SortingParameters SortingParameters)
        : IQuery<Result<PaginationResult<int>>>;
}
