using PANiXiDA.Core.Application.Messaging.Mediator.Contracts;
using PANiXiDA.Core.Application.Querying;
using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.ArchitectureTests.Application.Discovery;
using PANiXiDA.Core.ResultPattern;

namespace PANiXiDA.Core.ArchitectureTests.Application.UnitTests.Discovery;

public sealed class QueryResultsTests
{
    [Fact(DisplayName = "Exactly one public instance page unwraps a read model and repeated results count once")]
    public void ReadModels_WithPageAndDirectResult_ReturnsDistinctItems()
    {
        QueryResults.ReadModels(typeof(Combined)).ShouldBe([typeof(Item)]);
        QueryResults.ReadModels(typeof(MultiplePages)).ShouldBe([typeof(Pair)]);
        QueryResults.ReadModels(typeof(NoModel)).ShouldBeEmpty();
    }

    private sealed record Item : IReadModel;
    private sealed record Page(PaginationResult<Item> Items, string Label, List<int> Counts) : IReadModel
    {
        public static PaginationResult<Item> Other => throw new NotSupportedException();
    }

    private sealed record Pair(PaginationResult<Item> First, PaginationResult<Item> Second) : IReadModel;
    private sealed class Combined : IQuery<Result<Page>>, IQuery<Result<PaginationResult<Item>>>;
    private sealed class MultiplePages : IQuery<Result<Pair>>;
    private sealed class NoModel : IQuery<Result>;
}
