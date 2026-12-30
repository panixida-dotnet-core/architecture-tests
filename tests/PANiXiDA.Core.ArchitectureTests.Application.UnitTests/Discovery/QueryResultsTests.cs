using PANiXiDA.Core.Application.Messaging.Mediator.Contracts;
using PANiXiDA.Core.Application.Querying;
using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.Application.Querying.Sorting;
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

    [Fact(DisplayName = "A recursive pagination wrapper fails discovery without overflowing the runner stack")]
    public void ReadModels_WithRecursivePage_Throws()
    {
        Should.Throw<InvalidOperationException>(() => QueryResults.ReadModels(typeof(Recursive)))
            .Message.ShouldContain(nameof(Node));
    }

    private sealed record Node(PaginationResult<Node> Children) : IReadModel;
    private sealed record Recursive(PaginationParameters PaginationParameters, SortingParameters SortingParameters) : IQuery<Result<Node>>;
    private sealed record Item : IReadModel;
    private sealed record Page(PaginationResult<Item> Items, string Label, List<int> Counts) : IReadModel
    {
        public static PaginationResult<Item> Other => throw new NotSupportedException();
    }

    private sealed record Pair(PaginationResult<Item> First, PaginationResult<Item> Second) : IReadModel;
    private sealed record Combined(PaginationParameters PaginationParameters, SortingParameters SortingParameters)
        : IQuery<Result<Page>>, IQuery<Result<PaginationResult<Item>>>;
    private sealed class MultiplePages : IQuery<Result<Pair>>;
    private sealed class NoModel : IQuery<Result>;
}
