using FluentValidation;
using PANiXiDA.Core.Application.Messaging.Mediator.Contracts;
using PANiXiDA.Core.Application.Querying;
using PANiXiDA.Core.Application.Querying.Pagination;
using PANiXiDA.Core.Application.Querying.Sorting;
using PANiXiDA.Core.ArchitectureTests.Application.Validation;
using PANiXiDA.Core.ResultPattern;

namespace PANiXiDA.Core.ArchitectureTests.Application.UnitTests.Validation;

public sealed class QueryValidatorsTests
{
    [Fact(DisplayName = "Each validator must attach the right child on every matching property")]
    public void Violations_WithTwoValidatorsAndTwoProperties_ReportsOnlyMissingChildren()
    {
        var errors = QueryValidators.Violations(typeof(Search), typeof(PaginationParameters)).ToArray();

        errors.Length.ShouldBe(1);
        errors[0].ShouldContain("Incomplete: Next must use");
        errors[0].ShouldContain(nameof(PaginationParametersValidator));
    }

    [Fact(DisplayName = "A sorting validator for another read model fails even when the base type matches")]
    public void Violations_WithWrongSortingValidator_RequiresExactType()
    {
        var error = QueryValidators.Violations(typeof(Search), typeof(SortingParameters)).Single();

        error.ShouldContain("Incomplete: Sort must use");
        error.ShouldContain(typeof(ItemSortingValidator).FullName!);
    }

    [Fact(DisplayName = "A parameterized query requires a validator and a single result model with a valid sorting validator")]
    public void Violations_WithMissingOrAmbiguousTypes_ReportsTheCause()
    {
        var pagination = typeof(PaginationParameters);
        var sorting = typeof(SortingParameters);

        QueryValidators.Violations(typeof(Missing), pagination).Single().ShouldContain("missing IValidator<Missing>");
        QueryValidators.Violations(typeof(Missing), sorting).Single().ShouldContain("MissingModelSortingValidator");
        QueryValidators.Violations(typeof(WrongBase), sorting).Single().ShouldContain("OtherSortingValidator");
        QueryValidators.Violations(typeof(Ambiguous), sorting).Single().ShouldContain("exactly one result read model");
    }

    private sealed record Item : IReadModel;
    private sealed record MissingModel : IReadModel;
    private sealed record Other : IReadModel;
    private sealed class OtherSortingValidator;
    private sealed class ItemSortingValidator() : SortingParametersValidator(new HashSet<string>());
    private sealed class UnrelatedSortingValidator() : SortingParametersValidator(new HashSet<string>());
    private sealed record Search(PaginationParameters First, PaginationParameters Next, SortingParameters Sort) : IQuery<Result<Item>>;
    private sealed record Missing(PaginationParameters Page, SortingParameters Sort) : IQuery<Result<MissingModel>>;
    private sealed record WrongBase(SortingParameters Sort) : IQuery<Result<Other>>;
    private sealed record Ambiguous(SortingParameters Sort) : IQuery<Result<Item>>, IQuery<Result<Other>>;

    private sealed class Complete : AbstractValidator<Search>
    {
        public Complete()
        {
            RuleFor(query => query.First).SetValidator(new PaginationParametersValidator());
            RuleFor(query => query.Next).SetValidator(new PaginationParametersValidator());
            RuleFor(query => query.Sort).SetValidator(new ItemSortingValidator());
        }
    }

    private sealed class Incomplete : AbstractValidator<Search>
    {
        public Incomplete()
        {
            RuleFor(query => query.First).SetValidator(new PaginationParametersValidator());
            RuleFor(query => query.Next).NotNull();
            RuleFor(query => query.Sort).SetValidator(new UnrelatedSortingValidator());
        }
    }
}
