using PANiXiDA.Core.Application.Querying.Sorting;
using PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.Validation;
using PANiXiDA.Core.Infrastructure.Persistence.Ef.Read.Sorting;

namespace PANiXiDA.Core.ArchitectureTests.EntityFrameworkCore.UnitTests.Validation;

public sealed class ReadModelSortingTests
{
    [Fact(DisplayName = "A computed nonempty default passes and no sorting is required globally")]
    public void Violations_WithComputedDefaultOrNoDeclarations_Passes()
    {
        ReadModelSorting.Violations([]).ShouldBeEmpty();
        ReadModelSorting.Violations([typeof(Computed), typeof(AbstractSorting), typeof(IReadModelSorting<int>), typeof(List<int>)])
            .ShouldBeEmpty();
    }

    [Fact(DisplayName = "An empty default or an explicit implementation without a public getter fails")]
    public void Violations_WithoutPublicNonemptyValue_ListsInvalidTypes()
    {
        var errors = ReadModelSorting.Violations([typeof(Hidden), typeof(Empty), typeof(Inherited)]).ToArray();

        errors.Length.ShouldBe(3);
        errors[0].ShouldContain(typeof(Empty).FullName!);
        errors[1].ShouldContain(typeof(Hidden).FullName!);
        errors[2].ShouldContain(typeof(Inherited).FullName!);
    }

    private sealed class Computed : IReadModelSorting<int>
    {
        public static SortingParameters DefaultSorting => SortingParameters.Ascending("Id");
        public static IQueryable<int> ApplySorting(IQueryable<int> query, SortingParameters sortingParameters) => query;
    }

    private sealed class Empty : IReadModelSorting<int>
    {
        public static SortingParameters DefaultSorting => SortingParameters.None;
        public static IQueryable<int> ApplySorting(IQueryable<int> query, SortingParameters sortingParameters) => query;
    }

    private sealed class Hidden : IReadModelSorting<int>
    {
        static SortingParameters IReadModelSorting<int>.DefaultSorting => SortingParameters.Ascending("Id");
        public static IQueryable<int> ApplySorting(IQueryable<int> query, SortingParameters sortingParameters) => query;
    }

    private sealed class Inherited : AbstractSorting;

    private abstract class AbstractSorting : IReadModelSorting<int>
    {
        public static SortingParameters DefaultSorting => SortingParameters.Ascending("Id");
        public static IQueryable<int> ApplySorting(IQueryable<int> query, SortingParameters sortingParameters) => query;
    }
}
